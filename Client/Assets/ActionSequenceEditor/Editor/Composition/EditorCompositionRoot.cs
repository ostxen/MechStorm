using ActionSequenceEditor.Infrastructure;
using System;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Presentation;

namespace ActionSequenceEditor.Composition
{
    /// <summary>唯一共享对象的创建与销毁归组合根；不向使用方提供服务查询。</summary>
    public sealed class EditorCompositionRoot : IDisposable
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SequenceSession session;
        /// <summary>处理文档打开、保存和切换的服务。</summary>
        private readonly SequenceLifecycle lifecycle;
        /// <summary>按间隔保存文档的调度器。</summary>
        private readonly SequenceAutoSave autoSave;
        /// <summary>当前选中的节点。</summary>
        private readonly SelectionState selection;
        /// <summary>会话共享的剪贴板。</summary>
        private readonly ClipboardState clipboard;
        /// <summary>校验并修改序列层级的入口。</summary>
        private readonly StructureEditing structure;
        /// <summary>修改节点基本状态的服务。</summary>
        private readonly NodeEditing nodes;
        /// <summary>复制、剪切和粘贴节点的入口。</summary>
        private readonly ClipboardEditing clipboardEditing;
        /// <summary>属性编辑入口。</summary>
        private readonly PropertyEditing properties;
        /// <summary>片段集合或其编辑入口。</summary>
        private readonly ClipEditing clips;
        /// <summary>提供编辑器时间的时钟。</summary>
        private readonly IEditorClock clock;
        /// <summary>保存或读取会话恢复数据的服务。</summary>
        private readonly IRecoveryStore recovery;
        /// <summary>控制预览播放的入口。</summary>
        private readonly SequencePlayback playback;
        /// <summary>驱动序列预览的采样器。</summary>
        private readonly SequenceSampler sampler;
        /// <summary>打开或切换文档的入口。</summary>
        private readonly SequenceNavigation navigation;
        /// <summary>是否已释放此实例。</summary>
        private bool disposed;
        /// <summary>用当前编辑的序列会话和序列文档的读写入口初始化 EditorCompositionRoot。</summary>
        public EditorCompositionRoot(SequenceSession session, SequenceFileRepository repository = null)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            repository ??= new SequenceFileRepository();
            clock = new EditorClock(); recovery = new Infrastructure.SessionStateRecoveryStore();
            lifecycle = SequenceComposition.Lifecycle(session, repository);
            autoSave = new SequenceAutoSave(session, lifecycle, clock);
            sampler = new SequenceSampler(() => session.Sequence, session: session);
            playback = new SequencePlayback(sampler);
            selection = new SelectionState(session); clipboard = new ClipboardState();
            structure = new StructureEditing(session, () => selection.Items); nodes = new NodeEditing(session);
            clipboardEditing = new ClipboardEditing(session, structure, clipboard, new FragmentCodec(), item => selection.Set(new[] { item }, true));
            properties = new PropertyEditing(session, new PropertyValueFactory()); clips = new ClipEditing(session);
            navigation = new SequenceNavigation(session, lifecycle, repository, playback);
        }
        /// <summary>为一个窗口创建独立绑定。</summary>
        public WindowBinding CreateBinding(object owner, Action repaint, Action changed, EditorViewRegistry views,
            SettingsSession settings, Func<bool, string> chooseSavePath = null)
        {
            if (disposed) throw new ObjectDisposedException(nameof(EditorCompositionRoot));
            var dialogs = (owner as Views.IEditorDialogHost)?.Dialogs ?? new Views.IMGUI.EditorDialogAdapter();
            var sequencePresenter = CreateSequencePresenter(chooseSavePath, dialogs, () => settings.Current.DefaultSaveDirectory);
            return new WindowBinding(owner, repaint, changed, views, sequencePresenter,
                PlaybackComposition.Create(playback, sampler, clock, settings), CreateProperties(settings), settings,
                new SequenceViewContext(new SequenceViewSnapshotBuilder(() => session.Sequence, () => sampler.CurrentTime).Capture),
                () => navigation.Source != null ? navigation.Source.name : string.Empty, () => autoSave.LastSaved,
                (workspace, view) => TimelineComposition.Create(session, selection, structure, nodes, clipboardEditing, clips, clipboard,
                    sampler, workspace, view, settings, sequencePresenter, dialogs),
                items => selection.Set(items, false), () => playback.Stop());
        }
        /// <summary>装配当前窗口的序列命令。</summary>
        public SequencePresenter CreateSequencePresenter(Func<bool, string> chooseSavePath = null, Views.IEditorDialogs dialogs = null, Func<string> saveDirectory = null) => SequencePresenterComposition.Create(
            session, lifecycle, navigation, () => navigation.Source != null ? navigation.Source.name : "Action", autoSave.RecordSaved, chooseSavePath, dialogs, saveDirectory);
        /// <summary>创建属性编辑面板的控制器。</summary>
        public PropertyPresenter CreateProperties(SettingsSession settings) => PropertyComposition.Create(properties, nodes, clips, selection, settings);
        /// <summary>装配共享的编辑器更新驱动。</summary>
        public EditorUpdateDriver CreateDriver(EditorViewRegistry views, SettingsSession settings, Action<Exception> failed)
            => new EditorUpdateDriver(autoSave, playback, clock, views, settings, failed);
        /// <summary>连接属性面板与当前会话。</summary>
        public void ConnectInspector(Action show) => selection.InspectorRequested += show;
        /// <summary>解除属性面板与会话的连接。</summary>
        public void DisconnectInspector(Action show) => selection.InspectorRequested -= show;
        /// <summary>从保存的恢复数据重建编辑会话。</summary>
        public void RestoreRecovery()
        {
            var text = recovery.Read();
            if (!string.IsNullOrEmpty(text)) session.RestoreRecovery(text);
        }
        /// <summary>程序集重载前保存或释放会话状态。</summary>
        public void BeforeReload() { try { recovery.Write(session.CaptureRecovery()); } finally { Dispose(); } }
        /// <summary>停止当前序列的播放。</summary>
        public void StopPlayback() => playback.Stop();
        /// <summary>解除绑定并释放本实例持有的资源。</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try { playback.Dispose(); }
            finally { try { sampler.Dispose(); } finally { selection.Dispose(); session.Dispose(); } }
        }
    }
}
