using ActionSequenceEditor.Application;
using ActionSequenceEditor.Model;
using ActionSequenceEditor.Serialization;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>让会话使用受控隔离快照，不依赖具体 JSON 类型。</summary>
    public sealed class SessionSnapshotCodec : ISequenceSnapshot
    {
        /// <summary>记录当前内容供稍后读取或还原。</summary>
        public string Capture(ActionSequence sequence) => SequenceJsonCodec.Encode(sequence);
        /// <summary>从保存的内容恢复对象。</summary>
        public ActionSequence Restore(string snapshot) => SequenceJsonCodec.Decode(snapshot);
        /// <summary>生成用于比较内容是否变化的标识。</summary>
        public string GetContentKey(ActionSequence sequence) => SequenceJsonCodec.GetContentKey(sequence);
        /// <summary>校验序列结构并建立运行所需的节点关系。</summary>
        public void ValidateAndInitialize(ActionSequence sequence) => SequenceGraphValidation.Initialize(sequence, SequenceFormats.Context);
    }
}
