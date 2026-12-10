using ActionSequenceEditor.Model;
using System;
using System.Linq;

namespace ActionSequenceEditor.Application
{

    /// <summary>粘贴在单次事务中重验源和目标，异常不丢失剪切源。</summary>
    public sealed class ClipboardEditing
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SequenceSession session;
        /// <summary>校验并修改序列层级的入口。</summary>
        private readonly StructureEditing structure;
        /// <summary>当前操作共享的状态。</summary>
        private readonly ClipboardState state;
        /// <summary>复制和还原内容时使用的编解码器。</summary>
        private readonly IFragmentCodec codec;
        /// <summary>操作结束后选中结果的回调。</summary>
        private readonly Action<IDirectable> select;
        /// <summary>用当前编辑的序列会话和校验并修改序列层级的入口初始化 ClipboardEditing。</summary>
        public ClipboardEditing(SequenceSession session, StructureEditing structure, ClipboardState state, IFragmentCodec codec, Action<IDirectable> select)
        { this.session = session; this.structure = structure; this.state = state; this.codec = codec; this.select = select; }
        /// <summary>剪贴板中是否有可粘贴的节点。</summary>
        public bool HasClipboard => state.Snapshot != null;
        /// <summary>剪贴板快照记录的节点类型。</summary>
        public Type CopiedType => state.Type;
        /// <summary>复制当前内容供后续使用。</summary>
        public void Copy(IDirectable item, bool cut = false)
        {
            if (item == null || !structure.Contains(item) || cut && item.IsLocked)
                throw new InvalidOperationException("无法复制失效对象或剪切锁定对象。");
            var serialized = codec.Capture(item);
            state.Snapshot = serialized; state.Type = item.GetType(); state.CutSource = cut ? item : null;
            state.Item = item; state.IsCut = cut;
        }
        /// <summary>说明目标为何不能接收剪贴板内容。</summary>
        private string PasteError(IDirectable parent, float time)
        {
            if (state.Snapshot == null || state.Type == null) return "剪贴板为空。";
            if (session.Sequence == null) return "没有打开的文档。";
            if (float.IsNaN(time) || float.IsInfinity(time)) return "粘贴时间必须为有限值。";
            if (state.CutSource != null && structure.Contains(state.CutSource) && state.CutSource.IsLocked) return "剪切源已锁定。";
            if (parent == null && typeof(ActionTrack).IsAssignableFrom(state.Type))
                return StructureRules.AttachmentError(session.Sequence, state.Type, state.CutSource);
            if (parent == null || !structure.Contains(parent) || parent.IsLocked) return "粘贴目标已失效或锁定。";
            if (state.CutSource == parent) return "不能把对象剪切到自身。";
            return StructureRules.AttachmentError(parent, state.Type, state.CutSource);
        }
        /// <summary>目标是否允许粘贴当前内容。</summary>
        public bool CanPaste(IDirectable parent) => PasteError(parent, 0) == null;
        /// <summary>将剪贴板内容插入目标位置。</summary>
        public IDirectable Paste(IDirectable parent, float time = 0)
        {
            IDirectable clone = null;
            new EditOperation(session, "Paste", () => PasteError(parent, time), () =>
            {
                clone = codec.Restore(state.Type, state.Snapshot);
                if (clone == null) throw new InvalidOperationException("剪贴板反序列化失败。");
                if (state.CutSource != null && structure.Contains(state.CutSource)) structure.Delete(state.CutSource);
                if (parent is ActionGroup group && clone is ActionTrack track) group.Tracks.Add(track);
                else if (parent == null && clone is ActionTrack rootTrack) session.Sequence.AddRootContainer(rootTrack);
                else if (parent is ActionTrack target && clone is ActionClip clip) { clip.StartTime = Math.Max(0, time); target.Clips.Add(clip); }
                session.Sequence.Init();
            }).Execute();
            state.CutSource = null; state.IsCut = false; select(clone); return clone;
        }

        /// <summary>在当前位置复制节点。</summary>
        public void Duplicate(IDirectable item)
        {
            if (item == null || !structure.Contains(item) || item.IsLocked) throw new InvalidOperationException("锁定或失效对象不能复制副本。");
            var previousJson = state.Snapshot; var previousType = state.Type; var previousCut = state.CutSource;
            var previousItem = state.Item; var wasCut = state.IsCut;
            try { Copy(item); Paste(item.Parent, item is ActionClip clip ? clip.EndTime : 0); }
            catch
            {
                state.Snapshot = previousJson; state.Type = previousType; state.CutSource = previousCut;
                state.Item = previousItem; state.IsCut = wasCut; throw;
            }
        }
    }
}
