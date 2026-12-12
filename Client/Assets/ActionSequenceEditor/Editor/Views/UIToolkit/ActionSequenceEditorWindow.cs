using System;
using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;
using ActionSequenceEditor.Presentation;
using ActionSequenceEditor.Presentation.Timeline;

namespace ActionSequenceEditor.Views.UIToolkit
{
    /// <summary>原生窗口装配逐窗控件与Presenter，只持有自身工作区和捕获。</summary>
    public sealed class ActionSequenceEditorWindow : EditorWindow, IEditorDialogHost
    {
        /// <summary>为操作提供所需的用户对话框。</summary>
        public IEditorDialogs Dialogs { get; } = new EditorDialogAdapter();
        /// <summary>工具栏、轨道行和底栏的布局高度。</summary>
        public const float ToolBarHeight = 40, RowHeight = 28, BottomHeight = 16;
        /// <summary>左侧标题栏宽度（像素）。</summary>
        public float LeftWidth { get => Workspace.LeftWidth; set => Workspace.LeftWidth = value; }
        /// <summary>视口垂直滚动偏移（像素）。</summary>
        public float ScrollY { get => Workspace.ScrollY; set => Workspace.ScrollY = value; }
        /// <summary>负责绘制时间轴的画布。</summary>
        public TimelineCanvas Canvas { get; private set; }
        /// <summary>窗口的工具栏。</summary>
        private EditorToolBar toolBar;
        /// <summary>承载时间轴内容并支持滚动的视口。</summary>
        private TimelineViewport viewport;
        /// <summary>最近一次操作失败的原因。</summary>
        private Label error;
        /// <summary>当前操作的目标对象。</summary>
        private UIToolkitInspectorTarget target;
        /// <summary>属性编辑入口。</summary>
        private readonly SelectionPropertiesPanel properties = new SelectionPropertiesPanel();
        /// <summary>用于周期刷新视图的调度项。</summary>
        private IVisualElementScheduledItem refreshItem;
        /// <summary>记录上次窗口更新的时刻。</summary>
        private double lastTick;
        /// <summary>界面最近一次收到的错误。</summary>
        public string LastError { get; private set; }
        /// <summary>将窗口与共享会话连接的绑定。</summary>
        private Composition.WindowBinding binding;
        /// <summary>当前窗口的播放入口。</summary>
        public PlaybackPresenter Playback => binding.Playback;
        /// <summary>当前操作关联的序列。</summary>
        public SequencePresenter Sequence => binding.Sequence;
        /// <summary>当前窗口的时间轴视口状态。</summary>
        public TimelineWorkspace Workspace { get; } = new TimelineWorkspace();

        /// <summary>显式独立宿主与主入口共用控件和SaveChanges，不通过全局会话中转。</summary>
        public void Bind(Func<object, Action, Action, Composition.WindowBinding> createBinding)
        {
            OnDisable();
            binding = createBinding(this, Repaint, Refresh);
            InitializeWindow();
            CreateGUI();
        }

        /// <summary>打开序列编辑器窗口。</summary>
        [MenuItem("ActionSequenceEditor/UI Toolkit", false, -10)]
        public static void Open() => GetWindow<ActionSequenceEditorWindow>().Show();
        /// <summary>窗口启用时连接编辑会话。</summary>
        private void OnEnable()
        {
            OnDisable();
            binding = EditorHost.CreateBinding(this, Repaint, Refresh);
            InitializeWindow();
        }
        /// <summary>创建Inspector代理失败时仍释放本窗口已经取得的绑定。</summary>
        private void InitializeWindow()
        {
            try
            {
                EditorText.Load();
                Styles.Load();
                LeftWidth = Styles.TimelineLeftWidth;
                titleContent = new GUIContent(EditorText.Title + " · UI Toolkit"); minSize = new Vector2(500, 250);
                if (target != null) DestroyImmediate(target);
                target = CreateInstance<UIToolkitInspectorTarget>(); target.hideFlags = HideFlags.HideAndDontSave; target.Owner = this;
                properties.Bind(binding.Properties, Refresh);
                binding.SetTick(Tick);
                lastTick = EditorApplication.timeSinceStartup;
            }
            catch { OnDisable(); throw; }
        }
        /// <summary>窗口停用时解除绑定并释放状态。</summary>
        private void OnDisable()
        {
            var previous = binding; binding = null;
            try { ReleaseVisuals(); }
            finally
            {
                try { previous?.Dispose(); }
                finally
                {
                    properties.Dispose();
                    if (target != null) DestroyImmediate(target); target = null;
                }
            }
        }
        /// <summary>释放与窗口绑定的可视元素。</summary>
        private void ReleaseVisuals()
        {
            refreshItem?.Pause(); refreshItem = null;
            var canvas = Canvas; Canvas = null;
            toolBar = null; viewport = null; error = null;
            canvas?.Dispose();
            rootVisualElement.Clear();
        }
        /// <summary>窗口失去焦点时结束独占输入。</summary>
        private void OnLostFocus() => Canvas?.Cancel();
        /// <summary>执行一次编辑器更新。</summary>
        private void Tick()
        {
            if (binding == null) return;
            if (EditorApplication.timeSinceStartup - lastTick < 0.03) return;
            var delta = EditorApplication.timeSinceStartup - lastTick;
            lastTick = EditorApplication.timeSinceStartup;
            Canvas?.Tick(delta);
            Canvas?.Presenter.SetPlaybackState(Playback.Playing, Playback.RangePlaybackEnabled);
            if (Sequence.HasSequence) SyncView();
        }
        /// <summary>构建窗口的 UI Toolkit 控件树。</summary>
        public void CreateGUI()
        {
            if (binding == null) return;
            try { BuildGUI(); }
            catch { OnDisable(); throw; }
        }
        /// <summary>构建窗口所需的控件树。</summary>
        private void BuildGUI()
        {
            titleContent = new GUIContent(EditorText.Title + " · UI Toolkit");
            ReleaseVisuals();
            rootVisualElement.style.backgroundColor = new Color(.2f, .2f, .2f);
            toolBar = new EditorToolBar(binding, Run, ShowTimelineError, ShowSettings);
            rootVisualElement.Add(toolBar);
            Canvas = new TimelineCanvas(this);
            Canvas.Bind(binding.CreateTimeline(Workspace, Canvas));
            viewport = new TimelineViewport(Canvas, Workspace, SyncView);
            rootVisualElement.Add(viewport.Body); rootVisualElement.Add(viewport.Footer);
            error = new Label { name = "timeline-error" }; error.style.display = DisplayStyle.None; rootVisualElement.Add(error);
            Canvas.AttachRuler(); Canvas.RegisterCallback<GeometryChangedEvent>(_ => SyncView()); Refresh();
        }
        /// <summary>将播放头定位到指定时间。</summary>
        public void Seek(float time) { Playback.Seek(time); Canvas?.MarkDirtyRepaint(); }
        /// <summary>请求创建一个新的序列文档。</summary>
        public void CreateDocument() => Sequence.Invoke(SequenceIntent.Create);
        /// <summary>从界面发起打开文档的请求。</summary>
        public void OpenDocument() => Sequence.Invoke(SequenceIntent.Open);
        /// <summary>打开编辑器偏好设置。</summary>
        public void ShowSettings() => SettingsWindow.ShowFor(this, binding.CreateSettings);
        /// <summary>在窗口中展示时间轴错误。</summary>
        public void ShowTimelineError(string message)
        {
            LastError = message;
            if (error == null) return;
            error.text = message ?? ""; error.style.display = message == null ? DisplayStyle.None : DisplayStyle.Flex;
        }
        /// <summary>在当前宿主上下文执行操作。</summary>
        public void Run(Action action)
        {
            try { action(); }
            catch (Exception e) when (e is ArgumentException or System.IO.IOException or System.IO.InvalidDataException or UnauthorizedAccessException)
            {
                ShowTimelineError(e.Message);
                if (error == null) Debug.LogException(e);
                return;
            }
            ShowTimelineError(null);
        }
        /// <summary>根据最新状态更新视图。</summary>
        public void Refresh()
        {
            Canvas?.Presenter.Refresh();
            if (Canvas == null || refreshItem != null) return;
            refreshItem = rootVisualElement.schedule.Execute(() =>
            {
                refreshItem = null; if (Canvas == null || binding == null) return;
                hasUnsavedChanges = Sequence.Dirty;
                toolBar.RefreshSequence();
                Canvas.RefreshVisualState(); SyncView();
                properties.Refresh();
            });
        }
        /// <summary>将视图同步到当前编辑状态。</summary>
        public void SyncView()
        {
            if (toolBar == null || Canvas?.State == null || viewport == null) return;
            toolBar.style.display = Sequence.HasSequence ? DisplayStyle.Flex : DisplayStyle.None;
            toolBar.Sync(LeftWidth);
            viewport.Sync();
        }
        /// <summary>选中指定对象。</summary>
        public void Select(params IDirectable[] items) { binding.Select(items); ShowProperties(); }
        /// <summary>显示所选对象的属性。</summary>
        public void ShowProperties() { Selection.activeObject = target; Refresh(); }
        /// <summary>为目标创建对应的属性视图。</summary>
        public VisualElement CreatePropertyView() => properties.CreateView();
        /// <summary>将当前文档写回来源路径。</summary>
        private void Save()
        {
            Sequence.Invoke(SequenceIntent.Save);
        }
        /// <summary>响应窗口的保存请求。</summary>
        public override void SaveChanges() { Save(); if (!Sequence.Dirty) base.SaveChanges(); }
        /// <summary>放弃尚未保存的更改。</summary>
        public override void DiscardChanges()
        {
            Canvas?.Cancel();
            binding?.Sequence.Discard();
            base.DiscardChanges();
        }
    }
}
