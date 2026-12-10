using System;
using ActionSequenceEditor.Model;

namespace ActionSequenceEditor.Application
{
    /// <summary>快照隔离和内容比较由格式适配器实现，会话不解释磁盘格式。</summary>
    public interface ISequenceSnapshot
    {
        /// <summary>记录当前内容供稍后读取或还原。</summary>
        string Capture(ActionSequence document);
        /// <summary>从保存的内容恢复对象。</summary>
        ActionSequence Restore(string snapshot);
        /// <summary>生成用于比较内容是否变化的标识。</summary>
        string GetContentKey(ActionSequence document);
        /// <summary>校验序列结构并建立运行所需的节点关系。</summary>
        void ValidateAndInitialize(ActionSequence document);
    }

    /// <summary>将可靠字节提交与资源导入分离，使已提交状态不会因导入失败丢失。</summary>
    public interface ISequenceRepository
    {
        /// <summary>检查目标路径是否符合文档约束。</summary>
        string ValidatePath(string path);
        /// <summary>读取当前内容。</summary>
        SequenceOpenData Read(string path);
        /// <summary>写入文档并返回保存基线；已有来源须与预期版本匹配。</summary>
        SequenceCommit Commit(string path, ActionSequence document, byte[] expectedRevision);
        /// <summary>把已写入的文档导入资源数据库。</summary>
        void Import(string path);
    }

    /// <summary>独立导出不切换来源或改变会话、选择及捕获。</summary>
    public interface ISequenceExporter
    {
        /// <summary>按所选格式导出独立副本。</summary>
        void Export(ActionSequence document, string sourcePath, string target, string formatId);
    }

    /// <summary>撤销历史只传递隔离快照，不将 Unity 对象泄漏进应用层。</summary>
    public interface IUndoHistory : IDisposable
    {
        /// <summary>撤销或重做恢复快照后的通知。</summary>
        event Action<string> Restored;
        /// <summary>恢复到初始状态。</summary>
        void Reset(string snapshot);
        /// <summary>把快照加入撤销历史。</summary>
        void Record(string before, string after, string label);
    }

    /// <summary>恢复封套是宿主边界，不与作者磁盘格式或编辑逻辑耦合。</summary>
    public interface IRecoveryCodec
    {
        /// <summary>将内容编码为可保存的表示。</summary>
        string Encode(SequenceRecovery recovery);
        /// <summary>从持久化表示还原内容。</summary>
        SequenceRecovery Decode(string text);
    }

    /// <summary>提交结果携带经过校验的基线及精确落盘字节版本。</summary>
    public sealed class SequenceCommit
    {
        /// <summary>用于还原内容的快照。</summary>
        public string Snapshot { get; }
        /// <summary>用于判定内容相等的标识。</summary>
        public string ContentKey { get; }
        /// <summary>与已读文档对应的版本字节。</summary>
        private readonly byte[] revision;
        /// <summary>上次读到或写入的文件版本。</summary>
        public byte[] Revision => (byte[])revision.Clone();
        /// <summary>用用于还原内容的快照和与已读文档对应的版本字节初始化 SequenceCommit。</summary>
        public SequenceCommit(string snapshot, string content, byte[] revision)
        {
            Snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
            ContentKey = content ?? throw new ArgumentNullException(nameof(content));
            this.revision = (byte[])(revision ?? throw new ArgumentNullException(nameof(revision))).Clone();
        }
    }

    /// <summary>恢复保存当前图、保存基线和来源版本，不携带窗口工作区。</summary>
    [Serializable]
    public sealed class SequenceRecovery
    {
        /// <summary>用于识别过期状态的版本。</summary>
        public int Version;
        /// <summary>恢复会话所需的格式、快照、路径、保存基线和文件版本。</summary>
        public string FormatId, Json, Path, Saved, SavedJson, Revision;
    }
}
