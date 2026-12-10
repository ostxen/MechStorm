using System;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Model;

namespace ActionSequenceEditor.Presentation.Timeline
{
    /// <summary>按下到释放只保存候选，成功释放才开启一次作者事务。</summary>
    public sealed class StructureGesture
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SequenceSession session;
        /// <summary>提供当前对象所需的编辑操作。</summary>
        private readonly StructureEditing editing;
        /// <summary>计算时间轴元素位置的布局。</summary>
        private readonly TimelineLayout layout;
        /// <summary>本窗口独立维护的视口状态。</summary>
        private readonly TimelineWorkspace workspace;
        /// <summary>当前打开的来源资源。</summary>
        private ActionContainer source;
        /// <summary>当前指针对应的放置位置。</summary>
        private StructureDrop drop;
        /// <summary>开始操作时记录的版本。</summary>
        private long version;
        /// <summary>按下位置和当前指针位置（像素）。</summary>
        private float downX, downY, x, y;
        /// <summary>操作或输入状态是否有效。</summary>
        public bool Active => source != null;
        /// <summary>指针是否已进入拖动状态。</summary>
        public bool Dragging { get; private set; }
        /// <summary>用于展示放置位置的指示线。</summary>
        public InsertionIndicator Indicator { get; private set; }
        /// <summary>用当前编辑的序列会话和提供当前对象所需的编辑操作初始化 StructureGesture。</summary>
        public StructureGesture(SequenceSession session, StructureEditing editing, TimelineLayout layout, TimelineWorkspace workspace)
        { this.session = session; this.editing = editing; this.layout = layout; this.workspace = workspace; }
        /// <summary>开始处理本次手势。</summary>
        public bool Begin(ActionContainer item, float pointerX, float pointerY)
        {
            if (item is not IDirectable directable || directable.IsLocked || session.IsEditing) return false;
            source = item; version = session.Version; downX = x = pointerX; downY = y = pointerY;
            return true;
        }
        /// <summary>移动到指定位置。</summary>
        public void Move(float pointerX, float pointerY, TimelineSize size)
        {
            x = pointerX; y = pointerY;
            if (!Active) return;
            if (session.Version != version) { Cancel(); return; }
            if (!Dragging && (x - downX) * (x - downX) + (y - downY) * (y - downY) > 9) Dragging = true;
            Update(size);
        }
        /// <summary>时钟传入秒增量，边缘速度为0至300像素/秒，不越过内容范围。</summary>
        public void Tick(double deltaSeconds, TimelineSize size)
        {
            if (!Active || !Dragging) return;
            if (session.Version != version) { Cancel(); return; }
            if (x >= 0 && x < size.Width && y >= 0 && y < size.Height)
            {
                var velocity = y < 24 ? -300 * (24 - y) / 24 : y > size.Height - 24 ? 300 * (y - size.Height + 24) / 24 : 0;
                var maximum = Math.Max(0, layout.ContentHeight(size.RowHeight) - size.Height);
                workspace.ScrollY = (float)Math.Max(0, Math.Min(maximum, workspace.ScrollY + velocity * deltaSeconds));
            }
            Update(size);
        }
        /// <summary>按当前输入推进状态。</summary>
        private void Update(TimelineSize size)
        {
            drop = Dragging ? StructureDropGeometry.Hit(session.Sequence, source, layout, workspace, size, x, y) : default;
            var visible = drop.Hit && drop.Y >= 0 && drop.Y <= size.Height;
            Indicator = new InsertionIndicator(visible, drop.Hit && editing.MoveError(source, drop.Owner, drop.Boundary, version) == null, drop.Y, size.Width);
        }
        /// <summary>结束手势并提交有效修改。</summary>
        public void Finish()
        {
            var item = source; var target = drop; var currentVersion = version; var moved = Dragging;
            Cancel();
            if (!moved || !target.Hit) return;
            if (editing.Move(item, target.Owner, target.Boundary, currentVersion) && target.Owner != null)
                workspace.SetCollapsed(target.Owner, false);
        }
        /// <summary>放弃未提交的操作。</summary>
        public void Cancel() { source = null; drop = default; Dragging = false; Indicator = default; }
    }
}
