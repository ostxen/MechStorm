using System;
using System.Linq;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Model;
using ActionSequenceEditor.Presentation;

namespace ActionSequenceEditor.Presentation.Timeline
{
    /// <summary>时间轴当前独占的手势类型。</summary>
    public enum TimelineGestureMode { Idle, Structure, Move, ResizeLeft, ResizeRight, Marquee, Pan, Splitter, Seek }

    /// <summary>捕获和候选归单窗口实例，取消只触碰本实例创建的令牌。</summary>
    public sealed class TimelineInteraction
    {
        /// <summary>当前绑定或手势所属的对象。</summary>
        private readonly object owner = new object();
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SequenceSession session;
        /// <summary>当前选中的节点。</summary>
        private readonly SelectionState selection;
        /// <summary>本窗口独立维护的视口状态。</summary>
        private readonly TimelineWorkspace workspace;
        /// <summary>计算时间轴元素位置的布局。</summary>
        private readonly TimelineLayout layout;
        /// <summary>处理片段移动和缩放的手势。</summary>
        private readonly ClipGesture clip;
        /// <summary>校验并修改序列层级的入口。</summary>
        private readonly StructureGesture structure;
        /// <summary>读取和移动时间轴播放头的接口。</summary>
        private readonly ITimelinePlayhead playhead;
        /// <summary>读取显示快照的回调。</summary>
        private readonly Action<bool> capture;
        /// <summary>当前编辑器偏好设置。</summary>
        private readonly Func<EditorSettings> settings;
        /// <summary>按下位置、最近横坐标与拖动前的播放头位置。</summary>
        private float downX, downY, lastX, seekBefore;
        /// <summary>当前播放或输入的控制入口。</summary>
        private bool control;
        /// <summary>框选前保留的选择。</summary>
        private IDirectable[] selectionBefore;
        /// <summary>当前手势使用的指针按键。</summary>
        private PointerButton button;
        /// <summary>当前交互模式。</summary>
        public TimelineGestureMode Mode { get; private set; }
        /// <summary>框选区域的矩形。</summary>
        public TimelineRect? Marquee { get; private set; }
        /// <summary>轨道或分组的插入指示。</summary>
        public InsertionIndicator Insertion => structure.Indicator;
        /// <summary>显示本次拖动涉及的起止参考线。</summary>
        public ClipGuideState[] Guides => clip.Guides;
        /// <summary>指针是否应显示缩放形状。</summary>
        public bool ResizeCursor { get; private set; }
        /// <summary>当前视图是否持有指针捕获。</summary>
        public bool Captured => Mode != TimelineGestureMode.Idle;
        /// <summary>用当前编辑的序列会话和当前选中的节点初始化 TimelineInteraction。</summary>
        public TimelineInteraction(SequenceSession session, SelectionState selection, TimelineWorkspace workspace,
            TimelineLayout layout, ClipEditing editing, StructureEditing structureEditing, ITimelinePlayhead playhead, Func<EditorSettings> settings, Action<bool> capture)
        { this.session = session; this.selection = selection; this.workspace = workspace; this.layout = layout;
            this.playhead = playhead; this.settings = settings; this.capture = capture; clip = new ClipGesture(session, editing);
            structure = new StructureGesture(session, structureEditing, layout, workspace); }

        /// <summary>执行一次编辑器更新。</summary>
        public void Tick(double deltaSeconds, TimelineSize size)
        {
            if (Mode != TimelineGestureMode.Structure) return;
            structure.Tick(deltaSeconds, size);
            if (!structure.Active) Cancel();
        }

        /// <summary>处理一次指针输入。</summary>
        public void Pointer(PointerInput input, TimelineSize size)
        {
            if (input.Action == PointerAction.Cancel) { Cancel(); return; }
            if (input.Action == PointerAction.Down) { Down(input, size); return; }
            if (!Captured)
            {
                var hovered = input.Action == PointerAction.Move && input.X >= workspace.LeftWidth ? layout.HitClip(input.X, input.Y) : null;
                ResizeCursor = hovered != null && !hovered.IsLocked && hovered.CanScale()
                    && (input.X - layout.Bounds(hovered).X < 5 || layout.Bounds(hovered).Right - input.X < 5);
                return;
            }
            if (input.Action == PointerAction.Up)
            {
                if (input.Button != button) return;
                if (input.X < 0 || input.X >= size.Width || input.Y < 0 || input.Y >= size.Height) { Cancel(); return; }
                if (Mode == TimelineGestureMode.Structure) structure.Move(input.X, input.Y, size);
                Finish(); return;
            }
            if (input.Action == PointerAction.Move) Move(input, size);
        }
        /// <summary>从按下位置识别新的手势。</summary>
        private void Down(PointerInput input, TimelineSize size)
        {
            if (Captured || session.Sequence == null || session.IsEditing || input.Button == PointerButton.Secondary) return;
            if (input.X < 0 || input.X >= size.Width || input.Y < 0 || input.Y >= size.Height) return;
            downX = lastX = input.X; downY = input.Y; control = input.Control; button = input.Button;
            selectionBefore = selection.Items;
            if (input.Button == PointerButton.Middle) Mode = TimelineGestureMode.Pan;
            else if (input.Region == TimelineRegion.Ruler)
            { Mode = TimelineGestureMode.Seek; seekBefore = playhead.Time; playhead.Seek(Math.Max(0, layout.Transform.Time(input.X))); }
            else if (Math.Abs(input.X - workspace.LeftWidth) < 5) Mode = TimelineGestureMode.Splitter;
            else if (input.X < workspace.LeftWidth)
            {
                var row = layout.RowAt(input.Y, workspace, size);
                if (row == null) return;
                selection.Set(selection.ClickCandidate(row, input.Control, false), true);
                if (!structure.Begin((ActionContainer)row, input.X, input.Y)) return;
                Mode = TimelineGestureMode.Structure;
            }
            else
            {
                var target = layout.HitClip(input.X, input.Y);
                if (target == null)
                { Mode = TimelineGestureMode.Marquee; if (!input.Control) selection.Set(Array.Empty<IDirectable>(), false); }
                else
                {
                    if (!selection.Contains(target)) selection.Set(selection.ClickCandidate(target, input.Control, true), true);
                    if (target.IsLocked) return;
                    var bounds = layout.Bounds(target);
                    var edge = target.CanScale() ? input.X - bounds.X < 5 ? -1 : bounds.Right - input.X < 5 ? 1 : 0 : 0;
                    if (!clip.Begin(owner, target, selection.Items.OfType<ActionClip>(), edge, input.X, playhead.Time)) return;
                    Mode = edge < 0 ? TimelineGestureMode.ResizeLeft : edge > 0 ? TimelineGestureMode.ResizeRight : TimelineGestureMode.Move;
                    ResizeCursor = edge != 0;
                }
            }
            capture(true);
        }
        /// <summary>移动到指定位置。</summary>
        private void Move(PointerInput input, TimelineSize size)
        {
            if (Mode == TimelineGestureMode.Structure)
            { structure.Move(input.X, input.Y, size); if (!structure.Active) Cancel(); }
            else if (Mode == TimelineGestureMode.Pan) ViewportNavigation.Pan(workspace, size, input.X - lastX);
            else if (Mode == TimelineGestureMode.Splitter) workspace.LeftWidth = Math.Max(120, Math.Min(size.Width - 120, workspace.LeftWidth + input.X - lastX));
            else if (Mode == TimelineGestureMode.Seek) playhead.Seek(Math.Max(0, layout.Transform.Time(input.X)));
            else if (Mode == TimelineGestureMode.Marquee) Marquee = TimelineRect.Between(Math.Max(workspace.LeftWidth, downX), downY, Math.Max(workspace.LeftWidth, input.X), input.Y);
            else
            {
                if (!clip.Active) { Cancel(); return; }
                clip.Move(input.X, input.Shift, layout.Transform, settings());
            }
            lastX = input.X;
        }
        /// <summary>结束手势并提交有效修改。</summary>
        private void Finish()
        {
            var mode = Mode; var marquee = Marquee;
            Clear();
            selectionBefore = null;
            if (mode == TimelineGestureMode.Structure) structure.Finish();
            else if (mode == TimelineGestureMode.Marquee && marquee.HasValue)
            {
                var selected = layout.In(marquee.Value).Cast<IDirectable>();
                if (control) selected = selection.Items.Concat(selected).Distinct();
                selection.Set(selected.ToArray(), true);
            }
            else if (mode == TimelineGestureMode.Move || mode == TimelineGestureMode.ResizeLeft || mode == TimelineGestureMode.ResizeRight) clip.Finish();
        }
        /// <summary>放弃未提交的操作。</summary>
        public void Cancel()
        {
            var seek = Mode == TimelineGestureMode.Seek;
            var selected = Mode == TimelineGestureMode.Marquee ? selectionBefore : null;
            selectionBefore = null;
            try { Clear(); }
            finally
            {
                try { structure.Cancel(); }
                finally { clip.Cancel(); }
            }
            if (selected != null) selection.Set(selected.Where(item => session.Sequence != null && session.Sequence.directables.Contains(item)).ToArray(), false);
            if (seek) playhead.Seek(seekBefore);
        }
        /// <summary>清除本次交互留下的状态。</summary>
        private void Clear() { var captured = Captured; Mode = TimelineGestureMode.Idle; Marquee = null; ResizeCursor = false; if (captured) capture(false); }
    }
}
