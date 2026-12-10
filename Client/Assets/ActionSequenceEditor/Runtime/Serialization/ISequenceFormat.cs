using ActionSequenceEditor.Model;

namespace ActionSequenceEditor.Serialization
{
    /// <summary>定义格式转换能力，不承担文件提交或编辑会话职责。</summary>
    public interface ISequenceFormat
    {
        /// <summary>当前条目的标识。</summary>
        string Id { get; }
        /// <summary>格式在选择器中显示的名称。</summary>
        string DisplayName { get; }
        /// <summary>用于文件筛选的扩展名。</summary>
        string Extension { get; }
        /// <summary>是否支持读入此格式。</summary>
        bool CanRead { get; }
        /// <summary>是否支持写出此格式。</summary>
        bool CanWrite { get; }
        /// <summary>是否允许作为导出格式。</summary>
        bool CanExport { get; }
        /// <summary>按指定格式写出文档内容。</summary>
        byte[] Serialize(ActionSequence sequence, SequenceFormatOptions options, SequenceFormatContext context);
        /// <summary>从指定格式的内容还原序列。</summary>
        ActionSequence Deserialize(byte[] bytes, SequenceFormatContext context);
    }

    /// <summary>传递输出选项，不改变文档内容或格式能力。</summary>
    public readonly struct SequenceFormatOptions
    {
        /// <summary>是否使用紧凑输出。</summary>
        public bool Compact { get; }
        /// <summary>用是否使用紧凑输出初始化 SequenceFormatOptions。</summary>
        public SequenceFormatOptions(bool compact) { Compact = compact; }
    }

}
