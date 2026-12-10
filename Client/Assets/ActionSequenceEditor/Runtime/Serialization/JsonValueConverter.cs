using ActionSequenceEditor.Model;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ActionSequenceEditor.Serialization
{
    /// <summary>文档、快照与剪贴板共用受控字段契约，先验证整图再创建业务对象。</summary>
    public static class JsonValueConverter
    {
        /// <summary>解析和格式化数值使用的固定区域设置。</summary>
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        /// <summary>供读取或编辑的字段集合。</summary>
        private static readonly Dictionary<Type, FieldInfo[]> fields = new Dictionary<Type, FieldInfo[]>();
        /// <summary>报告无法转换的字段路径和原因。</summary>
        private static InvalidDataException Error(string path, string reason) => new InvalidDataException(path + ": " + reason);
        /// <summary>供属性面板展示的字段集合。</summary>
        public static FieldInfo[] Fields(Type type)
            => (FieldInfo[])FieldsFor(type).Clone();
        /// <summary>内部只枚举缓存，公开入口仍返回副本，避免业务调用者改写字段契约。</summary>
        private static FieldInfo[] FieldsFor(Type type)
        {
            if (fields.TryGetValue(type, out var found)) return found;
            var result = new List<FieldInfo>();
            for (var current = type; current != null && current != typeof(object); current = current.BaseType)
                result.AddRange(current.GetFields(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Where(f => !f.IsStatic && !f.IsNotSerialized
                        && (f.IsPublic || f.IsDefined(typeof(SerializeField), true))));
            if (result.Any(f => f.Name.StartsWith("$", StringComparison.Ordinal)) || result.GroupBy(f => f.Name, StringComparer.Ordinal).Any(g => g.Count() != 1))
                throw Error("$", "conflicting field keys on " + SequenceFormatContext.Identity(type));
            found = result.OrderBy(f => f.Name, StringComparer.Ordinal).ToArray(); fields.Add(type, found);
            return found;
        }
        /// <summary>构造指定类型的值节点。</summary>
        private static bool Node(Type type) => typeof(ActionSequence).IsAssignableFrom(type) || typeof(ActionGroup).IsAssignableFrom(type)
            || typeof(ActionTrack).IsAssignableFrom(type) || typeof(ActionClip).IsAssignableFrom(type);
        /// <summary>取得复合值各分量的表示。</summary>
        private static bool Components(Type type) => type == typeof(Vector2) || type == typeof(Vector3) || type == typeof(Vector4)
            || type == typeof(Quaternion) || type == typeof(Color) || type == typeof(Keyframe);
        /// <summary>复合值使用的分量名称。</summary>
        private static string[] ComponentNames(Type type)
        {
            if (type == typeof(Color)) return new[] { "r", "g", "b", "a" };
            if (type == typeof(Keyframe)) return new[] { "time", "value", "inTangent", "outTangent", "inWeight", "outWeight", "weightedMode" };
            return type == typeof(Vector2) ? new[] { "x", "y" } : type == typeof(Vector3) ? new[] { "x", "y", "z" } : new[] { "x", "y", "z", "w" };
        }
        /// <summary>读取指定分量的数值。</summary>
        private static object Component(object value, string name)
        {
            var field = value.GetType().GetField(name);
            return field != null ? field.GetValue(value) : value.GetType().GetProperty(name).GetValue(value);
        }
        /// <summary>取得分量应使用的数值类型。</summary>
        private static Type ComponentType(Type type, string name) => type.GetField(name)?.FieldType ?? type.GetProperty(name).PropertyType;
        /// <summary>将数值写入相应分量。</summary>
        private static void SetComponent(object value, string name, object component)
        {
            var field = value.GetType().GetField(name);
            if (field != null) field.SetValue(value, component); else value.GetType().GetProperty(name).SetValue(value, component);
        }
        /// <summary>取得数组或受支持列表类型的元素类型。</summary>
        private static Type Element(Type type)
        {
            if (type.IsArray && type.GetArrayRank() == 1) return type.GetElementType();
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)) return type.GetGenericArguments()[0];
            return null;
        }
        /// <summary>记录当前内容供稍后读取或还原。</summary>
        public static JsonValue Capture(object value, Type declaration, SequenceFormatContext context, bool authorContent = false)
            => Capture(value, declaration, context, authorContent, "$", new HashSet<object>(ReferenceComparer.Instance));
        /// <summary>记录当前内容供稍后读取或还原。</summary>
        private static JsonValue Capture(object value, Type declaration, SequenceFormatContext context, bool content, string path, HashSet<object> active)
        {
            if (value == null) return JsonValue.Null();
            var type = value.GetType();
            if (!declaration.IsAssignableFrom(type) || declaration == typeof(object)) throw Error(path, "unsupported declaration.");
            if (value is Object unity)
            {
                if (context.References == null) throw Error(path, "missing Unity reference resolver.");
                AssetReference reference;
                try { reference = context.References.Identify(unity, declaration); }
                catch { throw Error(path, "Unity reference cannot be persisted."); }
                ValidateReference(reference, path);
                return Map(("$unity", Map(("guid", JsonValue.String(reference.Guid)), ("localFileId", JsonValue.Number(reference.LocalFileId.ToString(Invariant))))));
            }
            if (type == typeof(string)) return JsonValue.String((string)value);
            if (type == typeof(bool)) return JsonValue.Boolean((bool)value);
            if (type == typeof(float))
            {
                return JsonValue.Number(JsonFloatEncoding.Single((float)value, path));
            }
            if (type == typeof(double))
            {
                var number = (double)value;
                if (double.IsNaN(number) || double.IsInfinity(number)) throw Error(path, "non-finite Double.");
                return JsonValue.Number(number == 0 && BitConverter.DoubleToInt64Bits(number) < 0 ? "-0.0" : number.ToString("R", Invariant));
            }
            if (type.IsEnum) { ValidateEnum(type, value, path); return JsonValue.Number(Convert.ChangeType(value, Enum.GetUnderlyingType(type), Invariant).ToString()); }
            if (Integer(type)) return JsonValue.Number(Convert.ToString(value, Invariant));
            if (!type.IsValueType && !active.Add(value)) throw Error(path, "cyclic value graph.");
            try
            {
                var element = Element(type);
                if (element != null)
                    return JsonValue.List(((IEnumerable)value).Cast<object>().Select((v, i) => Capture(v, element, context, content, path + "[" + i + "]", active)).ToArray());
                if (type == typeof(AnimationCurve))
                {
                    var curve = (AnimationCurve)value;
                    return Map(("keys", Capture(curve.keys, typeof(Keyframe[]), context, content, path + ".keys", active)),
                        ("preWrapMode", Capture(curve.preWrapMode, typeof(UnityEngine.WrapMode), context, content, path + ".preWrapMode", active)),
                        ("postWrapMode", Capture(curve.postWrapMode, typeof(UnityEngine.WrapMode), context, content, path + ".postWrapMode", active)));
                }
                if (Components(type)) return JsonValue.Object(ComponentNames(type).ToDictionary(n => n, n => Capture(Component(value, n), ComponentType(type, n), context, content, path + "." + n, active), StringComparer.Ordinal));
                RequireBusinessType(type, context, path);
                var members = new Dictionary<string, JsonValue>(StringComparer.Ordinal);
                if (Node(type) || type != declaration || declaration.IsAbstract || declaration.IsInterface) members.Add("$type", JsonValue.String(context.RequireIdentity(type, path)));
                foreach (var field in FieldsFor(type))
                {
                    members.Add(field.Name, Capture(field.GetValue(value), field.FieldType, context, content, path + "." + field.Name, active));
                }
                return JsonValue.Object(members);
            }
            finally { if (!type.IsValueType) active.Remove(value); }
        }
        /// <summary>按声明类型读取整数。</summary>
        private static bool Integer(Type type) => type == typeof(byte) || type == typeof(sbyte) || type == typeof(short) || type == typeof(ushort)
            || type == typeof(int) || type == typeof(uint) || type == typeof(long) || type == typeof(ulong);
        /// <summary>确认类型在允许反序列化的业务类型之列。</summary>
        private static void RequireBusinessType(Type type, SequenceFormatContext context, string path)
        {
            if (type == typeof(object) || typeof(IEnumerable).IsAssignableFrom(type) || typeof(Delegate).IsAssignableFrom(type)) throw Error(path, "unsupported value type.");
            context.RequireType(type, path);
        }
        /// <summary>校验枚举值是否符合声明。</summary>
        private static void ValidateEnum(Type type, object value, string path)
        {
            if (Enum.IsDefined(type, value)) return;
            if (type.IsDefined(typeof(FlagsAttribute), false))
            {
                try
                {
                    var all = Enum.GetValues(type).Cast<object>().Aggregate(0UL, (mask, v) => mask | Convert.ToUInt64(v, Invariant));
                    if ((Convert.ToUInt64(value, Invariant) & ~all) == 0) return;
                }
                catch (OverflowException) { }
            }
            throw Error(path, "undefined enum value.");
        }
        /// <summary>检查资源引用是否可解析。</summary>
        private static void ValidateReference(AssetReference reference, string path)
        {
            if (reference.Guid == null || reference.Guid.Length != 32 || reference.Guid.Any(c => !(c >= '0' && c <= '9' || c >= 'a' && c <= 'f'))
                || reference.Guid.All(c => c == '0') || reference.LocalFileId == 0) throw Error(path, "invalid Unity reference identity.");
        }
        /// <summary>把对象转换为具名成员集合。</summary>
        public static JsonValue Map(params (string Key, JsonValue Value)[] pairs) => JsonValue.Object(pairs.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal));
        /// <summary>检查对象包含的成员键。</summary>
        private static void Keys(JsonValue value, IEnumerable<string> expected, string path)
        {
            if (value.Kind != JsonValue.ValueKind.Object || !value.Members.Keys.OrderBy(k => k, StringComparer.Ordinal).SequenceEqual(expected.OrderBy(k => k, StringComparer.Ordinal)))
                throw Error(path, "missing, unknown or conflicting members.");
        }
        /// <summary>原始标量的内容。</summary>
        private static string Scalar(JsonValue value, JsonValue.ValueKind kind, string path)
        { if (value.Kind != kind) throw Error(path, "incorrect value kind."); return value.Scalar; }
        /// <summary>完整预检成功后才执行构造计划，后部非法字段不能触发前部业务构造副作用。</summary>
        public static object Restore(JsonValue value, Type declaration, SequenceFormatContext context)
        { var plan = Prepare(value, declaration, context, "$"); return plan(); }
        /// <summary>按目标声明类型还原值，并在类型不匹配时报告字段路径。</summary>
        private static Func<object> Prepare(JsonValue value, Type declaration, SequenceFormatContext context, string path)
        {
            if (declaration == typeof(object)) throw Error(path, "untyped object is unsupported.");
            if (value.Kind == JsonValue.ValueKind.Null)
            {
                if (declaration.IsValueType) throw Error(path, "null for value type.");
                return () => null;
            }
            if (typeof(Object).IsAssignableFrom(declaration))
            {
                Keys(value, new[] { "$unity" }, path); var reference = value.Members["$unity"];
                Keys(reference, new[] { "guid", "localFileId" }, path + ".$unity");
                var guid = Scalar(reference.Members["guid"], JsonValue.ValueKind.String, path);
                var idText = Scalar(reference.Members["localFileId"], JsonValue.ValueKind.Number, path);
                if (!long.TryParse(idText, NumberStyles.AllowLeadingSign, Invariant, out var id)) throw Error(path, "invalid localFileId.");
                var identity = new AssetReference(guid, id); ValidateReference(identity, path);
                if (context.References == null) throw Error(path, "missing Unity reference resolver.");
                Object resolved;
                try { resolved = context.References.Resolve(identity, declaration); }
                catch { throw Error(path, "unresolved Unity reference."); }
                if (resolved == null || !declaration.IsInstanceOfType(resolved)) throw Error(path, "missing or incompatible Unity reference.");
                return () => resolved;
            }
            if (declaration == typeof(string)) { var text = Scalar(value, JsonValue.ValueKind.String, path); return () => text; }
            if (declaration == typeof(bool)) { var boolean = Scalar(value, JsonValue.ValueKind.Boolean, path) == "true"; return () => boolean; }
            if (declaration.IsEnum || Integer(declaration) || declaration == typeof(float) || declaration == typeof(double))
            {
                var text = Scalar(value, JsonValue.ValueKind.Number, path); object number;
                try
                {
                    if (declaration == typeof(float))
                    {
                        number = JsonFloatEncoding.Single(text, path);
                    }
                    else if (declaration == typeof(double))
                    {
                        var parsed = double.Parse(text, NumberStyles.Float, Invariant);
                        if (double.IsNaN(parsed) || double.IsInfinity(parsed)) throw Error(path, "non-finite Double.");
                        number = parsed == 0 && text[0] == '-' ? BitConverter.Int64BitsToDouble(long.MinValue) : parsed;
                    }
                    else
                    {
                        if (text.IndexOfAny(new[] { '.', 'e', 'E' }) >= 0) throw Error(path, "integer required.");
                        number = Convert.ChangeType(text, declaration.IsEnum ? Enum.GetUnderlyingType(declaration) : declaration, Invariant);
                        if (declaration.IsEnum) { number = Enum.ToObject(declaration, number); ValidateEnum(declaration, number, path); }
                    }
                }
                catch (Exception error) when (error is FormatException || error is OverflowException) { throw Error(path, "numeric overflow or invalid number."); }
                return () => number;
            }
            var element = Element(declaration);
            if (element != null)
            {
                if (value.Kind != JsonValue.ValueKind.Array) throw Error(path, "array required.");
                var plans = value.Items.Select((v, i) => Prepare(v, element, context, path + "[" + i + "]")).ToArray();
                return () =>
                {
                    if (declaration.IsArray) { var array = Array.CreateInstance(element, plans.Length); for (var i = 0; i < plans.Length; i++) array.SetValue(plans[i](), i); return array; }
                    var list = (IList)Activator.CreateInstance(declaration); foreach (var plan in plans) list.Add(plan()); return list;
                };
            }
            if (declaration == typeof(AnimationCurve))
            {
                Keys(value, new[] { "keys", "preWrapMode", "postWrapMode" }, path);
                var keys = Prepare(value.Members["keys"], typeof(Keyframe[]), context, path + ".keys");
                var pre = Prepare(value.Members["preWrapMode"], typeof(UnityEngine.WrapMode), context, path + ".preWrapMode");
                var post = Prepare(value.Members["postWrapMode"], typeof(UnityEngine.WrapMode), context, path + ".postWrapMode");
                return () => new AnimationCurve((Keyframe[])keys()) { preWrapMode = (UnityEngine.WrapMode)pre(), postWrapMode = (UnityEngine.WrapMode)post() };
            }
            if (Components(declaration))
            {
                var names = ComponentNames(declaration); Keys(value, names, path);
                var plans = names.Select(n => Prepare(value.Members[n], ComponentType(declaration, n), context, path + "." + n)).ToArray();
                return () => { var result = Activator.CreateInstance(declaration); for (var i = 0; i < names.Length; i++) SetComponent(result, names[i], plans[i]()); return result; };
            }
            if (value.Kind != JsonValue.ValueKind.Object) throw Error(path, "object required.");
            var type = declaration;
            var tagged = value.Members.TryGetValue("$type", out var tag);
            if (Node(type) || type.IsAbstract || type.IsInterface || tagged)
            {
                if (!tagged) throw Error(path, "missing type identity.");
                type = context.ResolveType(Scalar(tag, JsonValue.ValueKind.String, path + ".$type"), declaration, path);
            }
            RequireBusinessType(type, context, path);
            var members = FieldsFor(type);
            Keys(value, members.Select(f => f.Name).Concat(tagged ? new[] { "$type" } : Array.Empty<string>()), path);
            var memberPlans = members.Select(f => Prepare(value.Members[f.Name], f.FieldType, context, path + "." + f.Name)).ToArray();
            return () =>
            {
                object result;
                try { result = Activator.CreateInstance(type, true); }
                catch { throw Error(path, "trusted constructor failed for " + SequenceFormatContext.Identity(type)); }
                for (var i = 0; i < members.Length; i++) members[i].SetValue(result, memberPlans[i]());
                return result;
            };
        }
        /// <summary>按引用身份比较对象，避免按业务值判重。</summary>
        internal sealed class ReferenceComparer : IEqualityComparer<object>
        {
            /// <summary>可复用的引用比较器实例。</summary>
            public static readonly ReferenceComparer Instance = new ReferenceComparer();
            /// <summary>判断两者是否代表同一个值。</summary>
            public new bool Equals(object x, object y) => ReferenceEquals(x, y);
            /// <summary>为相等性比较生成一致的哈希值。</summary>
            public int GetHashCode(object obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
        }
    }
}
