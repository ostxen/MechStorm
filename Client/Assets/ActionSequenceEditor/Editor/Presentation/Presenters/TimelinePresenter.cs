using System;
using System.Collections.Generic;
using System.Linq;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Model;
using ActionSequenceEditor.Presentation.Timeline;

namespace ActionSequenceEditor.Presentation
{
    /// <summary>每窗协调输入、工作区与显示快照，共享作者会话不共享捕获。</summary>
    public sealed class TimelinePresenter : IDisposable
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SequenceSession session;
        /// <summary>当前选中的节点。</summary>
        private readonly SelectionState selection;
        /// <summary>校验并修改序列层级的入口。</summary>
        private readonly StructureEditing structure;
        /// <summary>修改节点基本状态的服务。</summary>
        private readonly NodeEditing nodes;
        /// <summary>会话共享的剪贴板。</summary>
        private readonly ClipboardEditing clipboard;
        /// <summary>接收状态并展示结果的视图。</summary>
        private readonly ITimelineView view;
        /// <summary>读取和移动时间轴播放头的接口。</summary>
        private readonly ITimelinePlayhead playhead;
        /// <summary>当前编辑器偏好设置。</summary>
        private readonly Func<EditorSettings> settings;
        /// <summary>计算时间轴元素位置的布局。</summary>
        private readonly TimelineLayout layout = new TimelineLayout();
        /// <summary>处理用户选择及对话框的入口。</summary>
        private readonly TimelineInteraction interaction;
        /// <summary>当前视口的布局尺寸。</summary>
        private TimelineSize size = new TimelineSize(1000, 500);
        /// <summary>标记是否已释放或处于刷新过程中。</summary>
        private bool disposed, refreshing;
        /// <summary>保存播放和范围播放的显示状态。</summary>
        private bool playing, rangeEnabled;
        /// <summary>当前窗口的时间轴视口状态。</summary>
        public TimelineWorkspace Workspace { get; }
        /// <summary>视图当前使用的显示状态。</summary>
        public TimelineRenderState State { get; private set; }
        /// <summary>当前交互模式。</summary>
        public TimelineGestureMode Mode => interaction.Mode;
        /// <summary>需由窗口宿主执行的操作。</summary>
        public event Action<TimelineKey> HostAction;
        /// <summary>生成时间轴上下文菜单的服务。</summary>
        public TimelineMenuPresenter Menus { private get; set; }
        /// <summary>生成指定位置的菜单项。</summary>
        public IReadOnlyList<TimelineMenuEntry> Menu(float x, float y)
        {
            if (Menus == null || interaction.Captured) return Array.Empty<TimelineMenuEntry>();
            var item = x < State.ContentLeft ? layout.RowAt(y, Workspace, size) : (ActionSequenceEditor.IDirectable)layout.HitClip(x, y) ?? layout.RowAt(y, Workspace, size);
            var time = Math.Max(0, layout.Transform.Time(x)); var value = settings();
            if (value.MagnetSnapping) time = (float)Math.Round(time / value.TimeStep, MidpointRounding.ToEven) * value.TimeStep;
            return Menus.Build(item, x < State.ContentLeft, time);
        }
        /// <summary>构建分组操作菜单。</summary>
        public IReadOnlyList<TimelineMenuEntry> GroupMenu() => Menus?.Groups() ?? Array.Empty<TimelineMenuEntry>();
        /// <summary>执行用户选择的操作。</summary>
        public void Invoke(TimelineMenuEntry entry) => Run(() => { if (entry.Enabled) entry.Invoke(); });
        /// <summary>取得供视图识别目标的键。</summary>
        public int KeyFor(ActionSequenceEditor.IDirectable item) => layout.KeyFor(item);
        /// <summary>切换节点的锁定状态。</summary>
        public void ToggleLock(int key) => Run(() => nodes.ToggleLock(layout.Resolve(key)));
        /// <summary>切换节点的启用状态。</summary>
        public void ToggleActive(int key) => Run(() => nodes.ToggleActive(layout.Resolve(key)));
        /// <summary>同步播放及范围播放状态。</summary>
        public void SetPlaybackState(bool isPlaying, bool rangePlaybackEnabled) { playing = isPlaying; rangeEnabled = rangePlaybackEnabled; Refresh(); }
        /// <summary>更新视口滚动位置。</summary>
        public void Scroll(float value) => Run(() => Workspace.ScrollY = Math.Max(0, value));
        /// <summary>把指定时间范围移入视口。</summary>
        public void ViewRange(float minimum, float maximum) => Run(() => Workspace.SetRange(minimum, maximum));
        /// <summary>缩放至可显示完整内容。</summary>
        public void Fit() => Run(() => Workspace.SetRange(0, Math.Max(.25f, session.Sequence?.Length ?? 7)));
        /// <summary>只滚动发起创建的窗口；展开父组后按当前行几何揭示完整对象。</summary>
        public void Reveal(IDirectable item) => Run(() =>
        {
            var row = item is ActionClip selectedClip ? selectedClip.Parent : item;
            if (row?.Parent is ActionGroup group) Workspace.SetCollapsed(group, false);
            Refresh();
            var index = layout.Rows.ToList().IndexOf(row);
            if (index < 0) return;
            var top = index * size.RowHeight;
            if (top < Workspace.ScrollY) Workspace.ScrollY = top;
            else if (top + size.RowHeight > Workspace.ScrollY + size.Height)
                Workspace.ScrollY = top + size.RowHeight - size.Height;
        });
        /// <summary>用当前编辑的序列会话和当前选中的节点初始化 TimelinePresenter。</summary>
        public TimelinePresenter(SequenceSession session, SelectionState selection, StructureEditing structure, NodeEditing nodes, ClipboardEditing clipboard,
            ClipEditing clips, TimelineWorkspace workspace, ITimelinePlayhead playhead, Func<EditorSettings> settings, ITimelineView view)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.selection = selection ?? throw new ArgumentNullException(nameof(selection));
            this.structure = structure ?? throw new ArgumentNullException(nameof(structure));
            this.nodes = nodes ?? throw new ArgumentNullException(nameof(nodes));
            this.clipboard = clipboard ?? throw new ArgumentNullException(nameof(clipboard));
            Workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
            this.playhead = playhead ?? throw new ArgumentNullException(nameof(playhead));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            interaction = new TimelineInteraction(session, selection, workspace, layout, clips, structure, playhead, settings, view.SetCapture);
            session.ContentChanged += OnContentChanged; session.Changed += Refresh; selection.Changed += Refresh;
            try { Refresh(); }
            catch { Dispose(); throw; }
        }
        /// <summary>视口尺寸改变后重新计算布局。</summary>
        public void Resize(TimelineSize value) { RequireAlive(); size = value; Refresh(); }
        /// <summary>执行一次编辑器更新。</summary>
        public void Tick(double deltaSeconds)
        {
            RequireAlive();
            if (double.IsNaN(deltaSeconds) || double.IsInfinity(deltaSeconds) || deltaSeconds < 0) throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            Run(() => interaction.Tick(deltaSeconds, size));
        }
        /// <summary>处理一次指针输入。</summary>
        public void Pointer(PointerInput input) => Run(() => interaction.Pointer(input, size));
        /// <summary>处理鼠标滚轮输入。</summary>
        public void Wheel(WheelInput input) => Run(() =>
        {
            interaction.Cancel();
            if (input.X < Workspace.LeftWidth) Workspace.ScrollY = Math.Max(0, Workspace.ScrollY + input.Delta * 20);
            else ViewportNavigation.Zoom(Workspace, size, input.X, input.Delta, settings().ScrollWheelZooms);
        });
        /// <summary>切换行的展开或折叠状态。</summary>
        public void ToggleFold(int rowKey) => Run(() =>
        {
            if (layout.Resolve(rowKey) is ActionSequenceEditor.Model.ActionGroup group && group.Tracks.Count > 0)
                Workspace.SetCollapsed(group, !Workspace.IsCollapsed(group));
        });
        /// <summary>选中指定对象。</summary>
        public void Select(int key, bool add = false) => Run(() =>
        {
            var item = layout.Resolve(key);
            if (item == null) throw new InvalidOperationException("显示对象已失效。");
            selection.Set(selection.ClickCandidate(item, add, false), true);
        });
        /// <summary>处理尚未被文本输入框消费的时间轴快捷键。</summary>
        public void Key(KeyInput input)
        {
            if (input.TextConsumed) return;
            Run(() =>
            {
                if (input.Key == TimelineKey.Escape) { interaction.Cancel(); return; }
                if (input.Key == TimelineKey.Undo || input.Key == TimelineKey.Redo)
                { interaction.Cancel(); HostAction?.Invoke(input.Key); return; }
                if (interaction.Captured) return;
                switch (input.Key)
                {
                    case TimelineKey.Delete: structure.DeleteSelection(); break;
                    case TimelineKey.Copy: clipboard.Copy(selection.First); break;
                    case TimelineKey.Cut: clipboard.Copy(selection.First, true); break;
                    case TimelineKey.Duplicate: clipboard.Duplicate(selection.First); break;
                    case TimelineKey.Paste:
                        var parent = selection.First is ActionSequenceEditor.Model.ActionClip clip ? clip.Parent : selection.First;
                        clipboard.Paste(parent, playhead.Time); break;
                    default: HostAction?.Invoke(input.Key); break;
                }
            });
        }
        /// <summary>放弃未提交的操作。</summary>
        public void Cancel() => Run(interaction.Cancel);
        /// <summary>根据最新状态更新视图。</summary>
        public void Refresh()
        {
            if (disposed || refreshing) return;
            refreshing = true;
            try { State = layout.Build(session.Sequence, selection, Workspace, size, playhead.Time, interaction.Marquee, interaction.Insertion,
                interaction.Guides, interaction.ResizeCursor, playing, rangeEnabled); view.Render(State); }
            finally { refreshing = false; }
        }
        /// <summary>文档内容变化后同步状态。</summary>
        private void OnContentChanged() { interaction.Cancel(); Workspace.Bind(session.Sequence); }
        /// <summary>在当前宿主上下文执行操作。</summary>
        private void Run(Action action)
        {
            RequireAlive();
            try { action(); view.ShowError(null); }
            catch (Exception error)
            {
                var message = error.Message;
                try { interaction.Cancel(); }
                catch (Exception cleanup) { message += "; " + cleanup.Message; }
                view.ShowError(message);
            }
            finally { Refresh(); }
        }
        /// <summary>拒绝在对象释放后继续操作。</summary>
        private void RequireAlive() { if (disposed) throw new ObjectDisposedException(nameof(TimelinePresenter)); }
        /// <summary>解除绑定并释放本实例持有的资源。</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true; session.ContentChanged -= OnContentChanged; session.Changed -= Refresh; selection.Changed -= Refresh;
            try { interaction.Cancel(); }
            finally { layout.Clear(); HostAction = null; }
        }
    }
}
