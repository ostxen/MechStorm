using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using ActionSequenceEditor.Presentation;
using ActionSequenceEditor.Presentation.Timeline;

namespace ActionSequenceEditor.Views.UIToolkit
{
    /// <summary>时间轴容器只绑定值快照、原生控件和输入适配，不拥有作者手势状态。</summary>
    public sealed class TimelineCanvas : VisualElement, ITimelineView, IDisposable
    {
        /// <summary>当前绑定或手势所属的对象。</summary>
        private readonly ActionSequenceEditorWindow owner;
        /// <summary>刻度尺、插入线、标题、标签、欢迎页及参考线的容器。</summary>
        private readonly VisualElement ruler, insertion, headers, labels, welcome, guides;
        /// <summary>绘制拖动吸附提示的线条。</summary>
        private readonly VisualElement[] guideLines = new VisualElement[2];
        /// <summary>用于添加分组的按钮。</summary>
        private readonly Button addGroup;
        /// <summary>本视图使用的控件集合。</summary>
        private readonly TimelineControls controls;
        /// <summary>把原生输入转成时间轴操作的适配器。</summary>
        private TimelineInputAdapter input;
        /// <summary>是否已释放此实例。</summary>
        private bool disposed;
        /// <summary>向视图提供数据和操作的控制器。</summary>
        public TimelinePresenter Presenter { get; private set; }
        /// <summary>视图当前使用的显示状态。</summary>
        public TimelineRenderState State { get; private set; }
        /// <summary>当前捕获的指针编号。</summary>
        public int PointerId => input?.PointerId ?? -1;
        /// <summary>内容区域的左边界。</summary>
        public float Left => State?.ContentLeft ?? owner.LeftWidth + 9;
        /// <summary>时间与横向像素之间的缩放比例。</summary>
        public float Scale => State == null ? 1 : TimelineRenderer.Scale(State);
        /// <summary>将时间映射到可见区域的横坐标。</summary>
        public float X(float time) => State == null ? Left : TimelineRenderer.X(State, time);
        /// <summary>取得指针位置对应的时间。</summary>
        public float TimeAt(float x) => State == null ? 0 : State.Minimum + (x - Left) / Scale;
        /// <summary>用当前绑定或手势所属的对象初始化 TimelineCanvas。</summary>
        public TimelineCanvas(ActionSequenceEditorWindow owner)
        {
            this.owner = owner; name = "timeline-timeline"; focusable = true;
            styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/ActionSequenceEditor/Editor/Views/UIToolkit/TimelineCanvas.uss"));
            style.flexGrow = 1; style.minWidth = 0; style.overflow = Overflow.Hidden;
            generateVisualContent += context => TimelineRenderer.Body(context, State, contentRect);
            ruler = new VisualElement { name = "timeline-ruler", pickingMode = PickingMode.Ignore };
            ruler.style.position = Position.Absolute; ruler.style.top = 20; ruler.style.right = 0; ruler.style.height = 20;
            ruler.generateVisualContent += context => TimelineRenderer.Ruler(context, State, ruler.contentRect, owner.Playback);
            welcome = new VisualElement { name = "timeline-welcome" }; welcome.style.position = Position.Absolute;
            welcome.style.left = welcome.style.right = welcome.style.top = welcome.style.bottom = 0;
            welcome.style.alignItems = Align.Center; welcome.style.justifyContent = Justify.Center;
            if (Styles.Logo != null) { var logo = new Image { image = Styles.Logo }; logo.style.width = logo.style.height = 128; welcome.Add(logo); }
            var title = new Label(EditorText.Title); title.style.fontSize = 30; title.style.unityFontStyleAndWeight = FontStyle.Bold; welcome.Add(title);
            var create = new Button(owner.CreateDocument) { text = EditorText.CreateSequence };
            var open = new Button(owner.OpenDocument) { text = EditorText.OpenSequence };
            var preferences = new Button(owner.ShowSettings) { text = EditorText.Settings };
            foreach (var button in new[] { create, open, preferences })
            {
                button.style.fontSize = 16; button.style.width = 220; button.style.height = 44;
                button.style.marginTop = button == create ? 24 : 12; button.style.marginBottom = 0; welcome.Add(button);
            }
            create.style.backgroundColor = new Color(.56f, .56f, .63f);
            Add(welcome);
            headers = new VisualElement { name = "timeline-row-headers", pickingMode = PickingMode.Ignore };
            headers.style.position = Position.Absolute; headers.style.left = headers.style.top = 0; Add(headers);
            labels = new VisualElement { pickingMode = PickingMode.Ignore }; labels.style.position = Position.Absolute;
            labels.style.top = labels.style.right = labels.style.bottom = 0; labels.style.overflow = Overflow.Hidden; Add(labels);
            controls = new TimelineControls(headers, labels, ShowHeaderMenu);
            addGroup = new Button(ShowGroupMenu) { text = EditorText.MenuAddTrack, name = "timeline-add-group" };
            addGroup.style.position = Position.Absolute; addGroup.style.left = 15; addGroup.style.height = 24;
            addGroup.style.marginLeft = addGroup.style.marginRight = addGroup.style.marginTop = addGroup.style.marginBottom = 0; Add(addGroup);
            insertion = new VisualElement { name = "timeline-insertion-overlay", pickingMode = PickingMode.Ignore };
            insertion.style.position = Position.Absolute; insertion.style.left = insertion.style.right = insertion.style.top = insertion.style.bottom = 0;
            insertion.generateVisualContent += context => TimelineRenderer.Insertion(context, State?.Insertion ?? default); Add(insertion);
            guides = new VisualElement { name = "timeline-drag-guides", pickingMode = PickingMode.Ignore };
            guides.style.position = Position.Absolute; guides.style.top = 20; guides.style.bottom = 16; guides.style.right = 0; guides.style.overflow = Overflow.Hidden;
            for (var i = 0; i < guideLines.Length; i++)
            {
                var line = new VisualElement { name = "timeline-drag-guide-" + i, pickingMode = PickingMode.Ignore };
                line.style.position = Position.Absolute; line.style.top = line.style.bottom = 0; line.style.width = 1;
                line.generateVisualContent += context =>
                {
                    var painter = context.painter2D; var height = line.contentRect.height;
                    if (line.ClassListContains("timeline-guide-solid")) TimelineRenderer.Line(painter, Vector2.zero, new Vector2(0, height), Color.white);
                    else for (var y = 0f; y < height; y += 10) TimelineRenderer.Line(painter, new Vector2(0, y), new Vector2(0, Math.Min(y + 5, height)), new Color(.48f, .48f, .48f));
                };
                var label = new Label { pickingMode = PickingMode.Ignore }; label.style.position = Position.Absolute; label.style.top = 0;
                label.style.height = 18; label.style.fontSize = 12; label.style.color = Color.white; label.style.backgroundColor = new Color(0, 0, 0, .8f);
                label.style.unityTextAlign = TextAnchor.MiddleCenter; label.style.marginLeft = label.style.marginTop = 0;
                line.Add(label); guideLines[i] = line; guides.Add(line);
            }
            RegisterCallback<PointerUpEvent>(evt =>
            {
                if (evt.button != 1 || Presenter == null || Presenter.Mode != TimelineGestureMode.Idle) return;
                var point = this.WorldToLocal(evt.position);
                ShowMenu(Presenter.Menu(point.x, point.y), new Rect(evt.position.x, evt.position.y, 0, 0));
                evt.StopPropagation();
            });
            RegisterCallback<GeometryChangedEvent>(_ => Resize());
        }
        /// <summary>把视图连接到对应的数据和操作。</summary>
        public void Bind(TimelinePresenter presenter)
        {
            Presenter = presenter; input = new TimelineInputAdapter(this, owner.rootVisualElement, presenter);
            Resize(); presenter.Refresh();
        }
        /// <summary>调整大小并保持相应边界约束。</summary>
        private void Resize()
        {
            if (Presenter == null || disposed || float.IsNaN(contentRect.width) || float.IsNaN(contentRect.height)
                || float.IsNaN(owner.rootVisualElement.contentRect.width) || contentRect.width <= 0 || contentRect.height <= 0) return;
            Presenter.Resize(new TimelineSize(contentRect.width, contentRect.height, 28, Math.Max(1, owner.rootVisualElement.contentRect.width), 9));
        }
        /// <summary>用当前状态刷新视图。</summary>
        public void Render(TimelineRenderState state)
        {
            State = state;
            welcome.style.display = state.HasSequence ? DisplayStyle.None : DisplayStyle.Flex;
            ruler.style.display = addGroup.style.display = state.HasSequence ? DisplayStyle.Flex : DisplayStyle.None;
            if (Presenter != null) controls.Render(state, Presenter);
            addGroup.style.top = state.Rows.Count * state.Size.RowHeight - state.ScrollY + 2;
            addGroup.style.width = Mathf.Max(60, state.LeftWidth - 30);
            ruler.style.left = guides.style.left = state.ContentLeft;
            guides.style.display = state.Guides.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            for (var i = 0; i < guideLines.Length; i++)
            {
                var line = guideLines[i];
                if (i >= state.Guides.Count) { line.style.display = DisplayStyle.None; continue; }
                var guide = state.Guides[i]; line.style.display = guide.Visible ? DisplayStyle.Flex : DisplayStyle.None;
                line.style.left = X(guide.Time) - Left; line.EnableInClassList("timeline-guide-solid", guide.Solid);
                var label = line.Q<Label>(); label.text = guide.Time.ToString("0.00");
                var width = label.MeasureTextSize(label.text, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined).x + 5;
                label.style.width = width; label.style.left = -width * .5f; line.MarkDirtyRepaint();
            }
            EnableInClassList("timeline-resize-horizontal", state.ResizeCursor);
            MarkDirtyRepaint(); ruler.MarkDirtyRepaint(); insertion.MarkDirtyRepaint();
        }
        /// <summary>获取或释放指针捕获。</summary>
        public void SetCapture(bool captured) => input?.Capture(captured);
        /// <summary>向用户显示操作失败原因。</summary>
        public void ShowError(string message) => owner.ShowTimelineError(message);
        /// <summary>绑定时间刻度的显示区域。</summary>
        public void AttachRuler() { owner.rootVisualElement.Add(ruler); owner.rootVisualElement.Add(guides); }
        /// <summary>按最新布局刷新画布外观。</summary>
        public void RefreshVisualState() => Presenter?.Refresh();
        /// <summary>同步添加分组按钮的位置和可见性。</summary>
        public void SyncAddGroup() => Presenter?.Refresh();
        /// <summary>根据可见时间范围更新刻度尺。</summary>
        /// <summary>键盘步进与工具栏共用播放控制器。</summary>
        internal bool Shortcut(KeyCode key) => owner.Sequence.HasSequence && owner.Playback.Shortcut(key);

        public void SyncRuler() { ruler.style.left = Left; ruler.MarkDirtyRepaint(); }
        /// <summary>取得片段在视口中的矩形。</summary>
        public Rect ClipRect(IDirectable item, int row)
        {
            var key = Presenter.KeyFor(item); var clip = State.Clips.First(value => value.Key == key);
            return TimelineRenderer.Rect(clip.Bounds);
        }
        /// <summary>放弃未提交的操作。</summary>
        public void Cancel() { if (!disposed) Presenter?.Cancel(); }
        /// <summary>执行一次编辑器更新。</summary>
        public void Tick(double deltaSeconds) { if (!disposed) Presenter?.Tick(deltaSeconds); }
        /// <summary>打开分组上下文菜单。</summary>
        public void ShowGroupMenu() => ShowMenu(Presenter.GroupMenu(), addGroup.worldBound);
        /// <summary>打开轨道标题菜单。</summary>
        private void ShowHeaderMenu(int key)
        {
            var row = State.Rows.Single(value => value.Key == key);
            ShowMenu(Presenter.Menu(30, row.Bounds.Y + row.Bounds.Height * .5f),
                new Rect(this.LocalToWorld(new Vector2(State.LeftWidth - 18, row.Bounds.Y + row.Bounds.Height)), Vector2.zero));
        }
        /// <summary>显示指定位置的操作菜单。</summary>
        private void ShowMenu(IReadOnlyList<TimelineMenuEntry> entries, Rect anchor)
        {
            if (Presenter.Mode != TimelineGestureMode.Idle) return;
            TimelineDropdown.Show(entries, this, anchor, entry => Presenter.Invoke(entry));
        }
        /// <summary>解除绑定并释放本实例持有的资源。</summary>
        public void Dispose()
        {
            if (disposed) return;
            Presenter?.Dispose(); input?.Dispose(); disposed = true;
            ruler.RemoveFromHierarchy(); guides.RemoveFromHierarchy(); State = null;
        }
    }
}
