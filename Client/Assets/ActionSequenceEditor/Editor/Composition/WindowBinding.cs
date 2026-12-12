using System;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Presentation;
using ActionSequenceEditor.Presentation.Timeline;

namespace ActionSequenceEditor.Composition
{
    /// <summary>逐窗绑定仅拥有Presenter、视图注册和释放，不接收共享作者服务集合。</summary>
    public sealed class WindowBinding : IDisposable, ISettingsView
    {
        /// <summary>当前绑定或手势所属的对象。</summary>
        private readonly object owner;
        /// <summary>控制窗口重绘、变化通知和停止播放的回调。</summary>
        private readonly Action repaint, changed, stopPlayback;
        /// <summary>已绑定的编辑器视图。</summary>
        private readonly EditorViewRegistry views;
        /// <summary>提供最近保存时间。</summary>
        private readonly Func<DateTime> lastSave;
        /// <summary>取得当前文档的显示名称。</summary>
        private readonly Func<string> getSourceName;
        /// <summary>为指定视图创建时间轴控制器。</summary>
        private readonly Func<TimelineWorkspace, ITimelineView, TimelinePresenter> createTimeline;
        /// <summary>操作结束后选中结果的回调。</summary>
        private readonly Action<IDirectable[]> select;
        /// <summary>当前编辑器偏好设置。</summary>
        private readonly SettingsSession settings;
        /// <summary>是否已释放此实例。</summary>
        private bool disposed;
        /// <summary>当前操作关联的序列。</summary>
        public SequencePresenter Sequence { get; }
        /// <summary>当前窗口的播放入口。</summary>
        public PlaybackPresenter Playback { get; }
        /// <summary>当前窗口的属性面板入口。</summary>
        public PropertyPresenter Properties { get; }
        /// <summary>当前窗口的设置入口。</summary>
        public SettingsPresenter Settings { get; }
        /// <summary>供自定义视图读取的序列上下文。</summary>
        public SequenceViewContext Extensions { get; }
        /// <summary>当前生效的编辑器设置。</summary>
        public EditorSettings CurrentSettings { get; private set; }
        /// <summary>设置面板上一次报告的错误。</summary>
        public string SettingsError { get; private set; }
        /// <summary>当前文档的显示名称。</summary>
        public string SourceName => getSourceName();
        /// <summary>复用窗口在文档变化时计算的状态，避免 IMGUI 每次重绘都序列化文档。</summary>
        public bool DocumentDirty => owner is UnityEditor.EditorWindow window ? window.hasUnsavedChanges : Sequence.Dirty;
        /// <summary>有路径时即使文件名恰好等于类型名，也必须按文件名区分文档。</summary>
        public string DocumentLabel
        {
            get
            {
                if (!string.IsNullOrEmpty(Sequence.DocumentPath)) return System.IO.Path.GetFileNameWithoutExtension(Sequence.DocumentPath);
                var name = SourceName;
                var type = Sequence.SequenceType;
                if (type == null || !string.IsNullOrEmpty(name)) return name;
                return (Attribute.GetCustomAttribute(type, typeof(NameAttribute)) as NameAttribute)?.name ?? type.Name;
            }
        }
        /// <summary>未落盘的文档没有可展示的资源路径。</summary>
        public string DocumentTooltip => string.IsNullOrEmpty(Sequence.DocumentPath)
            ? DocumentLabel + "\n" + EditorText.OpenSequenceTooltip
            : System.IO.Path.GetFileName(Sequence.DocumentPath) + "\n" + Sequence.DocumentPath + "\n" + EditorText.OpenSequenceTooltip;
        /// <summary>最近一次保存的显示时间。</summary>
        public DateTime LastSave => lastSave();
        /// <summary>用当前绑定或手势所属的对象和请求窗口重新绘制初始化 WindowBinding。</summary>
        public WindowBinding(object owner, Action repaint, Action changed, EditorViewRegistry views,
            SequencePresenter sequencePresenter, PlaybackPresenter playback, PropertyPresenter properties, SettingsSession settings,
            SequenceViewContext extensions, Func<string> getSourceName, Func<DateTime> lastSave,
            Func<TimelineWorkspace, ITimelineView, TimelinePresenter> createTimeline, Action<IDirectable[]> select, Action stopPlayback)
        {
            this.owner = owner ?? throw new ArgumentNullException(nameof(owner));
            this.repaint = repaint ?? throw new ArgumentNullException(nameof(repaint));
            this.changed = changed ?? throw new ArgumentNullException(nameof(changed));
            this.views = views ?? throw new ArgumentNullException(nameof(views));
            this.lastSave = lastSave ?? throw new ArgumentNullException(nameof(lastSave));
            this.getSourceName = getSourceName ?? throw new ArgumentNullException(nameof(getSourceName));
            this.createTimeline = createTimeline ?? throw new ArgumentNullException(nameof(createTimeline));
            this.select = select ?? throw new ArgumentNullException(nameof(select));
            this.stopPlayback = stopPlayback ?? throw new ArgumentNullException(nameof(stopPlayback));
            this.settings = settings;
            Sequence = sequencePresenter; Playback = playback; Properties = properties; Extensions = extensions;
            Settings = SettingsPresenterComposition.Create(this, settings);
            views.Attach(owner, repaint, changed);
            Sequence.Changed += OnChanged;
        }
        /// <summary>接收状态变更并更新视图。</summary>
        private void OnChanged()
        {
            if (disposed) return;
            try { changed(); }
            finally { repaint(); }
        }
        /// <summary>用当前状态刷新视图。</summary>
        public void Render(EditorSettings state) { CurrentSettings = state; repaint(); }
        /// <summary>向用户显示操作失败原因。</summary>
        public void ShowError(string message) { SettingsError = message; repaint(); }
        /// <summary>选中指定对象。</summary>
        public void Select(params IDirectable[] items) { select(items); views.Repaint(); }
        /// <summary>设置窗口更新时调用的回调。</summary>
        public void SetTick(Action tick) => views.SetTick(owner, tick);
        /// <summary>为指定视图创建设置控制器。</summary>
        public SettingsPresenter CreateSettings(ISettingsView view) => SettingsPresenterComposition.Create(view, settings);
        /// <summary>为指定视图创建时间轴控制器。</summary>
        public TimelinePresenter CreateTimeline(TimelineWorkspace workspace, ITimelineView view) => createTimeline(workspace, view);
        /// <summary>为保存按钮构建可用操作菜单。</summary>
        public void PopulateSaveMenu(Action<string, Action> add) => SequencePresenterComposition.PopulateSaveMenu(Sequence, add);
        /// <summary>关闭本窗只取消本窗草稿；最后一个视图解除注册时才停止共享播放。</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true; Sequence.Changed -= OnChanged;
            try { Properties.CancelDraft(); }
            finally
            {
                try { Settings.Dispose(); }
                finally { views.Detach(owner); if (views.Count == 0) stopPlayback(); }
            }
        }
    }
}
