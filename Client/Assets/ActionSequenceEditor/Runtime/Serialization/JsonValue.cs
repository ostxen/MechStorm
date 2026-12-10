using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ActionSequenceEditor.Serialization
{
    /// <summary>保存与磁盘格式无关的只读值树，供字段转换及作者内容比较共用。</summary>
    public sealed class JsonValue
    {
        /// <summary>序列化值可以表示的 JSON 种类。</summary>
        public enum ValueKind { Null, Boolean, Number, String, Array, Object }
        /// <summary>当前 JSON 值的种类。</summary>
        public ValueKind Kind { get; }
        /// <summary>原始标量的内容。</summary>
        public string Scalar { get; }
        /// <summary>供调用方读取的条目。</summary>
        public IReadOnlyList<JsonValue> Items { get; }
        /// <summary>对象的具名成员。</summary>
        public IReadOnlyDictionary<string, JsonValue> Members { get; }
        /// <summary>用当前 JSON 值的种类和原始标量的内容初始化 JsonValue。</summary>
        private JsonValue(ValueKind kind, string scalar = null, IEnumerable<JsonValue> items = null, IDictionary<string, JsonValue> members = null)
        {
            Kind = kind; Scalar = scalar;
            Items = items == null ? null : Array.AsReadOnly(items.ToArray());
            Members = members == null ? null : new System.Collections.ObjectModel.ReadOnlyDictionary<string, JsonValue>(new SortedDictionary<string, JsonValue>(members, StringComparer.Ordinal));
        }
        /// <summary>创建表示空值的节点。</summary>
        public static JsonValue Null() => new JsonValue(ValueKind.Null);
        /// <summary>创建表示布尔值的节点。</summary>
        public static JsonValue Boolean(bool value) => new JsonValue(ValueKind.Boolean, value ? "true" : "false");
        /// <summary>从已验证的数字文本构造 JSON 数值节点。</summary>
        public static JsonValue Number(string value) => new JsonValue(ValueKind.Number, value);
        /// <summary>创建字符串值节点。</summary>
        public static JsonValue String(string value) => value == null ? Null() : new JsonValue(ValueKind.String, value);
        /// <summary>创建数组值节点。</summary>
        public static JsonValue List(IEnumerable<JsonValue> items) => new JsonValue(ValueKind.Array, items: items);
        /// <summary>创建对象值节点。</summary>
        public static JsonValue Object(IDictionary<string, JsonValue> members) => new JsonValue(ValueKind.Object, members: members);
        /// <summary>类型及长度前缀区分值边界；顺序遵守字段契约，不以JSON排版比较内容。</summary>
        public string ContentKey()
        {
            var result = new StringBuilder();
            AppendKey(result); return result.ToString();
        }
        /// <summary>将节点的规范表示追加到内容标识。</summary>
        private void AppendKey(StringBuilder result)
        {
            result.Append((int)Kind).Append(':');
            if (Scalar != null) result.Append(Scalar.Length).Append(':').Append(Scalar);
            if (Items != null) { result.Append(Items.Count).Append('['); foreach (var item in Items) item.AppendKey(result); result.Append(']'); }
            if (Members != null) { result.Append(Members.Count).Append('{'); foreach (var pair in Members) { result.Append(pair.Key.Length).Append(':').Append(pair.Key); pair.Value.AppendKey(result); } result.Append('}'); }
        }
    }

}
