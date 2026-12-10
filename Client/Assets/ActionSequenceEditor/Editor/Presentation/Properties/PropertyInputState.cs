using System;
using System.Collections.Generic;

namespace ActionSequenceEditor.Presentation
{
    /// <summary>字段身份不携带路径或作者引用，只能由签发它的Presenter解析。</summary>
    public readonly struct PropertyFieldId : IEquatable<PropertyFieldId>
    {
        /// <summary>分配字段标识的面板。</summary>
        internal object Issuer { get; }
        /// <summary>字段标识所属的代次。</summary>
        internal long Generation { get; }
        /// <summary>条目在当前集合中的下标。</summary>
        internal int Index { get; }
        /// <summary>视图用于识别同一输入的稳定标识。</summary>
        public object ViewKey { get; }
        /// <summary>用分配字段标识的面板和区分不同运行周期的标识初始化 PropertyFieldId。</summary>
        internal PropertyFieldId(object issuer, long generation, int index, object viewKey)
        { Issuer = issuer; Generation = generation; Index = index; ViewKey = viewKey; }
        /// <summary>判断两者是否代表同一个值。</summary>
        public bool Equals(PropertyFieldId other) => ReferenceEquals(Issuer, other.Issuer)
            && Generation == other.Generation && Index == other.Index;
        /// <summary>判断两者是否代表同一个值。</summary>
        public override bool Equals(object other) => other is PropertyFieldId id && Equals(id);
        /// <summary>为相等性比较生成一致的哈希值。</summary>
        public override int GetHashCode() => (Issuer?.GetHashCode() ?? 0) ^ Generation.GetHashCode() ^ Index;
    }

    /// <summary>新属性接口只交付值和声明，不暴露FieldInfo、PropertyPath或作者对象。</summary>
    public sealed class PropertyInputState
    {
        /// <summary>当前条目的标识。</summary>
        public PropertyFieldId Id { get; }
        /// <summary>展示或查找时使用的名称。</summary>
        public string Name { get; }
        /// <summary>界面显示的字段标签。</summary>
        public string Label { get; }
        /// <summary>值对应的实际类型。</summary>
        public Type Type { get; }
        /// <summary>当前字段值。</summary>
        public object Value { get; }
        /// <summary>字段是否尚未赋值。</summary>
        public bool IsNull { get; }
        /// <summary>多选目标之间的值是否不同。</summary>
        public bool Mixed { get; }
        /// <summary>字段是否声明了取值范围。</summary>
        public bool HasRange { get; }
        /// <summary>允许的最小值。</summary>
        public float Minimum { get; }
        /// <summary>允许的最大值。</summary>
        public float Maximum { get; }
        /// <summary>资源选择器要求的类型。</summary>
        public Type ResourceType { get; }
        /// <summary>字段是否提供预设选项。</summary>
        public bool HasOptions { get; }
        /// <summary>供下拉控件显示的选项文字。</summary>
        public IReadOnlyList<string> OptionLabels { get; }
        /// <summary>与当前值对应的选项下标。</summary>
        public int OptionIndex { get; }
        /// <summary>当前节点的直接子项。</summary>
        public IReadOnlyList<PropertyInputState> Children { get; }
        /// <summary>用标识目标条目的编号和显示给用户的名称初始化 PropertyInputState。</summary>
        internal PropertyInputState(PropertyFieldId id, string name, string label, Type type, object value,
            bool isNull, bool mixed, FieldDescriptor description, string[] options, int optionIndex, PropertyInputState[] children)
        {
            Id = id; Name = name; Label = label; Type = type; Value = value; IsNull = isNull; Mixed = mixed;
            HasRange = description?.HasRange ?? false; Minimum = description?.Minimum ?? 0;
            Maximum = description?.Maximum ?? 0; ResourceType = description?.ResourceType;
            HasOptions = description?.OptionType != null;
            OptionLabels = Array.AsReadOnly((string[])options.Clone()); OptionIndex = optionIndex;
            Children = Array.AsReadOnly(children);
        }
    }

    /// <summary>属性目标同样只携带显示信息，名称和时间意图使用不透明身份回传。</summary>
    public sealed class PropertyTargetState
    {
        /// <summary>当前条目的标识。</summary>
        public PropertyFieldId Id { get; }
        /// <summary>值对应的实际类型。</summary>
        public Type Type { get; }
        /// <summary>供界面显示的标题。</summary>
        public string Title { get; }
        /// <summary>显示给用户的类型说明。</summary>
        public string Description { get; }
        /// <summary>展示或查找时使用的名称。</summary>
        public string Name { get; }
        /// <summary>目标是否禁止编辑。</summary>
        public bool Locked { get; }
        /// <summary>是否允许修改显示名称。</summary>
        public bool CanRename { get; }
        /// <summary>面板所显示的片段状态。</summary>
        public ClipPropertyState Clip { get; }
        /// <summary>供属性面板展示的字段集合。</summary>
        public IReadOnlyList<PropertyInputState> Fields { get; }
        /// <summary>用标识目标条目的编号和菜单项或资源对应的类型初始化 PropertyTargetState。</summary>
        internal PropertyTargetState(PropertyFieldId id, Type type, string title, string description,
            string name, bool locked, bool canRename, ClipPropertyState clip, IReadOnlyList<PropertyInputState> fields)
        {
            Id = id; Type = type; Title = title; Description = description; Name = name;
            Locked = locked; CanRename = canRename; Clip = clip; Fields = fields;
        }
    }

    /// <summary>诊断只交付本次文档代次和不透明位置，不暴露可写片段。</summary>
    public readonly struct PropertyIssueState
    {
        /// <summary>用于标识当前条目或存储位置的键。</summary>
        public int Key { get; }
        /// <summary>用于识别过期状态的版本。</summary>
        public long Version { get; }
        /// <summary>向用户显示的消息。</summary>
        public string Message { get; }
        /// <summary>用用于标识当前条目或存储位置的键和开始操作时记录的版本初始化 PropertyIssueState。</summary>
        internal PropertyIssueState(int key, long version, string message)
        { Key = key; Version = version; Message = message; }
    }

}
