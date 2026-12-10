using ActionSequenceEditor.Application;

namespace ActionSequenceEditor.Presentation
{
    /// <summary>一次延迟字段输入的身份与基线；草稿不会持有作者事务。</summary>
    public sealed class PropertyDraft
    {
        /// <summary>文档的资源路径。</summary>
        internal PropertyPath Path { get; }
        /// <summary>用于识别过期状态的版本。</summary>
        internal long Version { get; }
        /// <summary>草稿关联的字段标识。</summary>
        internal PropertyFieldId? FieldId { get; set; }
        /// <summary>编辑开始前的值。</summary>
        public object Original { get; }
        /// <summary>多选对象各自的初始值。</summary>
        internal object[] Originals { get; }
        /// <summary>当前字段值。</summary>
        public object Value { get; internal set; }
        /// <summary>操作或输入状态是否有效。</summary>
        public bool Active { get; internal set; } = true;
        /// <summary>用读写所用的文件路径和开始操作时记录的版本初始化 PropertyDraft。</summary>
        internal PropertyDraft(PropertyPath path, long version)
        { Path = path; Version = version; Originals = path.ReadValues(); Original = Value = Originals[0]; }
    }
}
