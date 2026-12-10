using ActionSequenceEditor.Model;
using System;

namespace ActionSequenceEditor.Application
{
    /// <summary>名称、锁定与启用是节点编辑，不承担结构创建或移动。</summary>
    public sealed class NodeEditing
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SequenceSession session;
        /// <summary>用当前编辑的序列会话初始化 NodeEditing。</summary>
        public NodeEditing(SequenceSession session) => this.session = session ?? throw new ArgumentNullException(nameof(session));
        /// <summary>修改显示名称。</summary>
        public void Rename(IDirectable item, string name)
        {
            new EditOperation(session, "Rename", () => Error(item, false), () =>
            {
                if (item is ActionGroup group) group.Name = name ?? "";
                else if (item is ActionTrack track) track.Name = name ?? "";
                else if (item is ActionClip clip) clip.Name = name ?? "";
            }).Execute();
        }
        /// <summary>切换节点的锁定状态。</summary>
        public void ToggleLock(IDirectable item)
        {
            new EditOperation(session, "Toggle lock", () => Error(item, true), () => item.IsLocked = !item.IsLocked).Execute();
        }
        /// <summary>切换节点的启用状态。</summary>
        public void ToggleActive(IDirectable item)
        {
            new EditOperation(session, "Toggle active", () => Error(item, false), () => item.IsActive = !item.IsActive).Execute();
        }
        /// <summary>本次操作的错误说明。</summary>
        private string Error(IDirectable item, bool changingLock)
            => !StructureRules.Contains(session.Sequence, item) || (changingLock ? item.Parent?.IsLocked == true : item.IsLocked)
                ? "对象已失效或锁定。" : null;
    }
}
