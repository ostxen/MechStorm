using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace ActionSequenceEditor
{
    /// <summary>缓存业务字段声明，不发现或创建任何编辑器适配器。</summary>
    public sealed class FieldDescriptor
    {
        /// <summary>避免重复反射查询的元数据缓存。</summary>
        private static readonly Dictionary<Type, IReadOnlyList<FieldDescriptor>> cache = new Dictionary<Type, IReadOnlyList<FieldDescriptor>>();
        /// <summary>供读取或编辑的字段集合。</summary>
        private static readonly Dictionary<FieldInfo, FieldDescriptor> fields = new Dictionary<FieldInfo, FieldDescriptor>();
        /// <summary>提供该字段的声明类型及反射读写入口。</summary>
        public FieldInfo Field { get; }
        /// <summary>界面显示的字段标签。</summary>
        public string Label { get; }
        /// <summary>决定当前字段显隐的字段名。</summary>
        private readonly string relatedField;
        /// <summary>允许当前字段显示的匹配值。</summary>
        private readonly object[] relatedValues;
        /// <summary>声明可选整数常量的类型。</summary>
        public Type OptionType { get; }
        /// <summary>资源选择器要求的类型。</summary>
        public Type ResourceType { get; }
        /// <summary>字段是否声明了取值范围。</summary>
        public bool HasRange { get; }
        /// <summary>允许的最小值。</summary>
        public float Minimum { get; }
        /// <summary>允许的最大值。</summary>
        public float Maximum { get; }
        /// <summary>已按显示顺序排列的可选常量。</summary>
        public IReadOnlyList<FieldInfo> Constants { get; }
        /// <summary>字段是否从属性面板隐藏。</summary>
        public bool Hidden { get; }
        /// <summary>用定位指定字段初始化 FieldDescriptor。</summary>
        private FieldDescriptor(FieldInfo field)
        {
            Field = field; Label = field.GetCustomAttribute<MenuNameAttribute>()?.showName;
            // 只复制声明值，不向视图暴露可修改的Attribute实例。
            var condition = field.GetCustomAttribute<OptionRelateParamAttribute>();
            relatedField = condition?.argsName;
            relatedValues = condition == null ? Array.Empty<object>() : (object[])condition.argsValue.Clone();
            OptionType = field.GetCustomAttribute<OptionParamAttribute>()?.classType;
            ResourceType = field.GetCustomAttribute<SelectObjectPathAttribute>()?.type;
            var range = field.GetCustomAttribute<RangeAttribute>();
            HasRange = range != null; Minimum = range?.min ?? 0; Maximum = range?.max ?? 0;
            Hidden = field.IsDefined(typeof(HideInInspector));
            Constants = Array.AsReadOnly(OptionType == null ? Array.Empty<FieldInfo>() : OptionType.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral && f.FieldType == typeof(int)).OrderBy(f => f.GetCustomAttribute<OptionSortAttribute>()?.sort ?? 99).ToArray());
        }
        /// <summary>获取并复用指定成员或类型的元数据。</summary>
        public static FieldDescriptor For(FieldInfo field)
        {
            if (!fields.TryGetValue(field, out var description)) fields[field] = description = new FieldDescriptor(field);
            return description;
        }
        /// <summary>获取并复用指定成员或类型的元数据。</summary>
        public static IReadOnlyList<FieldDescriptor> For(Type type)
        {
            if (!cache.TryGetValue(type, out var result)) cache[type] = result = Array.AsReadOnly(type.GetFields(BindingFlags.Public | BindingFlags.Instance).Select(For).ToArray());
            return result;
        }
        /// <summary>判断该字段在当前对象上是否应显示。</summary>
        public bool Visible(object owner)
        {
            if (Hidden) return false;
            var related = relatedField == null ? null : owner.GetType().GetField(relatedField);
            return related == null || relatedValues.Any(value => Equals(value, related.GetValue(owner)));
        }
        /// <summary>与当前值对应的选项下标。</summary>
        public int OptionIndex(object value) => Constants.ToList().FindIndex(f => Equals(f.GetRawConstantValue(), value));
    }

}
