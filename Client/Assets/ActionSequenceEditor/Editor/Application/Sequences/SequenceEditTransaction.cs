using System;

namespace ActionSequenceEditor.Application
{
    /// <summary>手势必须显式 Commit；直接 Dispose 会取消未提交的候选，不会自动提交。</summary>
    public sealed class SequenceEditTransaction : IDisposable
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SequenceSession session;
        /// <summary>拥有当前资源或操作的对象。</summary>
        internal object Owner { get; }
        /// <summary>用当前编辑的序列会话和当前绑定或手势所属的对象初始化 SequenceEditTransaction。</summary>
        internal SequenceEditTransaction(SequenceSession session, object owner) { this.session = session; Owner = owner; }
        /// <summary>当前对象是否启用或事务是否仍有效。</summary>
        public bool IsActive => session.Owns(this);
        /// <summary>在事务仍有效时应用修改，失败时取消事务。</summary>
        public bool Update(Action action)
        {
            if (!IsActive) return false;
            try { action(); return true; }
            catch { Cancel(); throw; }
        }
        /// <summary>确认本次修改并结束当前操作。</summary>
        public void Commit(string label = "Edit document") => session.Commit(this, label);
        /// <summary>放弃未提交的操作。</summary>
        public void Cancel() => session.Cancel(this);
        /// <summary>解除绑定并释放本实例持有的资源。</summary>
        public void Dispose() => Cancel();
    }
}
