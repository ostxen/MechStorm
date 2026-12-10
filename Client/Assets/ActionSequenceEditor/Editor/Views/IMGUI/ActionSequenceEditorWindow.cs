using UnityEditor;
using UnityEngine;
using ActionSequenceEditor.Presentation.Timeline;

namespace ActionSequenceEditor.Views.IMGUI
{
    /// <summary>本窗口拥有时间轴 Presenter 和输入捕获；文档、选择和播放头由宿主共享。</summary>
    public class ActionSequenceEditorWindow : EditorWindow
    {
        /// <summary>连接此窗口与共享编辑会话的绑定。</summary>
        internal Composition.WindowBinding Binding { get; private set; }
        /// <summary>当前窗口的时间轴视口状态。</summary>
        public TimelineWorkspace Workspace { get; } = new TimelineWorkspace();
        /// <summary>打开序列编辑器窗口。</summary>
        [MenuItem("ActionSequenceEditor/IMGUI", false, 0)]
        public static void Open()
        {
            GetWindow<ActionSequenceEditorWindow>().Show();
        }

        /// <summary>尚未打开文档时显示的欢迎界面。</summary>
        private WelcomeView _welcomeView;
        /// <summary>窗口的工具栏。</summary>
        private EditorToolBar toolBar;
        /// <summary>当前窗口使用的时间轴。</summary>
        public TimelineSurface Timeline { get; private set; }
        /// <summary>向视图提供数据和操作的控制器。</summary>
        public Presentation.TimelinePresenter Presenter => Timeline?.Presenter;
        /// <summary>当前窗口的播放入口。</summary>
        public Presentation.PlaybackPresenter Playback => Binding.Playback;
        /// <summary>当前操作关联的序列。</summary>
        public Presentation.SequencePresenter Sequence => Binding.Sequence;
        /// <summary>记录上次窗口更新的时刻。</summary>
        private double lastTick;
        /// <summary>为时间轴内容预留的顶部偏移。</summary>
        internal Vector2 ContentOffset { get; private set; }

        /// <summary>独立宿主显式提供会话，复用同一窗口入口而不替换全局作者图。</summary>
        public void Bind(System.Func<object, System.Action, System.Action, Composition.WindowBinding> createBinding)
        {
            OnDisable();
            try
            {
                Binding = createBinding(this, Repaint, OnSequenceChanged);
                InitializeWindow();
            }
            catch { OnDisable(); throw; }
        }

        #region Init

        /// <summary>初始化窗口使用的视图和操作入口。</summary>
        void InitializeAll()
        {
            EditorText.Load();
            Styles.Load();
            Workspace.LeftWidth = Styles.TimelineLeftWidth;
            _welcomeView = new WelcomeView(Sequence, rect => SettingsWindow.Show(rect, Binding.CreateSettings));
            toolBar = new EditorToolBar(Binding, Workspace);
            Timeline?.Dispose(); Timeline = new TimelineSurface(this, Binding, Workspace);
        }

        #endregion

        #region Lifecycle
        /// <summary>窗口启用时连接编辑会话。</summary>
        void OnEnable()
        {
            OnDisable();
            try { Binding = ActionSequenceEditorHost.CreateBinding(this, Repaint, OnSequenceChanged); InitializeWindow(); }
            catch { OnDisable(); throw; }
        }

        /// <summary>初始化失败也走同一释放路径，不能遗留逐窗更新或属性订阅。</summary>
        private void InitializeWindow()
        {
            Binding.SetTick(OnEditorUpdate);

            minSize = new Vector2(500, 250);

            InitializeAll();
            hasUnsavedChanges = Sequence.Dirty;
            lastTick = EditorApplication.timeSinceStartup;
            titleContent = new GUIContent(EditorText.Title);
        }

        /// <summary>窗口停用时解除绑定并释放状态。</summary>
        void OnDisable()
        {
            var surface = Timeline; Timeline = null;
            var previous = Binding; Binding = null;
            try { surface?.Dispose(); }
            finally
            {
                try { previous?.Dispose(); }
                finally
                {
                    _welcomeView = null; toolBar = null;
                }
            }
        }

        /// <summary>在编辑器更新时刷新窗口状态。</summary>
        void OnEditorUpdate()
        {
            if (Binding == null) return;
            var now = EditorApplication.timeSinceStartup;
            Presenter?.Tick(now - lastTick); lastTick = now;
            Presenter?.SetPlaybackState(Playback.Playing, Playback.RangePlaybackEnabled);
        }

        /// <summary>切换或修改序列后同步视图。</summary>
        private void OnSequenceChanged() { if (Binding == null) return; hasUnsavedChanges = Sequence.Dirty; Repaint(); }

        /// <summary>绘制当前 IMGUI 界面并处理输入。</summary>
        void OnGUI()
        {
            ContentOffset = GUIUtility.GUIToScreenPoint(Vector2.zero) - position.position;
            if (titleContent.text != EditorText.Title) titleContent = new GUIContent(EditorText.Title);
            try { DrawEditor(); }
            catch { CancelOwnEdit(); throw; }

        }

        /// <summary>绘制已打开文档的编辑界面。</summary>
        void DrawEditor()
        {
            // 关闭/重载已释放表面后，宿主仍可能补发一次GUI事件。
            if (Timeline == null) return;
            if (!Sequence.HasSequence)
            {
                _welcomeView.OnGUI();
                return;
            }

            if (Event.current.type == EventType.MouseMove)
            {
                Repaint();
            }

            Timeline.Draw(new Rect(0, 0, position.width, position.height), () =>
            {
                GUILayout.BeginArea(new Rect(0, 0, position.width, 40), EditorStyles.helpBox);
                try { toolBar.OnGUI(new Rect(0, 0, position.width, 40)); }
                finally { GUILayout.EndArea(); }
            });
        }

        /// <summary>响应窗口的保存请求。</summary>
        public override void SaveChanges() { Sequence.Invoke(Presentation.SequenceIntent.Save); if (!Sequence.Dirty) base.SaveChanges(); }
        /// <summary>放弃尚未保存的更改。</summary>
        public override void DiscardChanges()
        {
            CancelOwnEdit();
            Binding?.Sequence.Discard();
            base.DiscardChanges();
        }

        /// <summary>窗口失去焦点时结束独占输入。</summary>
        void OnLostFocus()
        {
            CancelOwnEdit();
        }

        /// <summary>仅取消由本窗口发起的编辑。</summary>
        internal void CancelOwnEdit()
        {
            Presenter?.Cancel();
        }

        #endregion

    }
}