using ActionSequenceEditor.Infrastructure;
using ActionSequenceEditor.Application;

namespace ActionSequenceEditor.Composition
{
    /// <summary>显式装配会话及其独占撤销桥，不提供全局服务查询。</summary>
    public static class SequenceComposition
    {
        /// <summary>创建调用方所需的实例。</summary>
        public static SequenceSession Create(SequenceFileRepository repository = null) => new SequenceSession(
            new SessionSnapshotCodec(), repository ?? new SequenceFileRepository(), new UnityUndoHistory(), new JsonRecoveryCodec());
        /// <summary>文档生命周期操作入口。</summary>
        public static SequenceLifecycle Lifecycle(SequenceSession session, SequenceFileRepository repository) =>
            new SequenceLifecycle(session, repository, new SequenceExportService(), new SequenceFactory());
    }
}
