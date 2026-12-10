using UnityEditor;
using UnityEngine;

namespace ActionSequenceEditor
{
    /// <summary>共享视觉资源与布局常量，不持有逐窗滚动或作者状态。</summary>
    [InitializeOnLoad]
    public static class Styles
    {
        /// <summary>持久化时间轴初始宽度所用的键。</summary>
        private const string InitialWidthKey = "NBSkillWidth";
        /// <summary>时间轴左侧区域当前宽度。</summary>
        private static float _timelineLeftWidth;

        /// <summary>欢迎页或工具栏使用的标志。</summary>
        public static Texture2D Logo;
        /// <summary>可着色的白色纹理。</summary>
        public static Texture2D WhiteTexture => EditorGUIUtility.whiteTexture;
        /// <summary>界面背景纹理。</summary>
        public static Texture2D BackgroundTexture;

        /// <summary>跳转到第一帧的图标。</summary>
        public static Texture2D FirstFrameIcon;
        /// <summary>跳转到最后一帧的图标。</summary>
        public static Texture2D LastFrameIcon;
        /// <summary>向后步进一帧的图标。</summary>
        public static Texture2D NextFrameIcon;
        /// <summary>开始播放的图标。</summary>
        public static Texture2D PlayIcon;
        /// <summary>向前步进一帧的图标。</summary>
        public static Texture2D PrevFrameIcon;
        /// <summary>范围播放图标。</summary>
        public static Texture2D RangeIcon;
        /// <summary>暂停播放的图标。</summary>
        public static Texture2D PauseIcon;
        /// <summary>停止播放的图标。</summary>
        public static Texture2D StopIcon;

        /// <summary>切换节点可见状态的图标。</summary>
        public static Texture2D EyeIcon;
        /// <summary>切换锁定状态的图标。</summary>
        public static Texture2D LockIcon;
        /// <summary>创建新内容的图标。</summary>
        public static Texture2D CreateIcon;
        /// <summary>打开操作菜单的图标。</summary>
        public static Texture2D MenuIcon;
        /// <summary>显示折叠状态的图标。</summary>
        public static Texture2D CollapsedIcon;
        /// <summary>显示展开状态的图标。</summary>
        public static Texture2D ExpandedIcon;

        /// <summary>返回上一级的图标。</summary>
        public static Texture2D BackIcon;
        /// <summary>保存文档的图标。</summary>
        public static Texture2D SaveIcon;
        /// <summary>打开偏好设置的图标。</summary>
        public static Texture2D SettingsIcon;
        /// <summary>切换时间吸附的图标。</summary>
        public static Texture2D MagnetIcon;

        /// <summary>标示播放头位置的图标。</summary>
        public static Texture2D TimelineTimeCursorIcon;
        /// <summary>标示范围播放起点的图标。</summary>
        public static Texture2D TimelineStartPlaybackIcon;
        /// <summary>标示范围播放终点的图标。</summary>
        public static Texture2D TimelineEndPlaybackIcon;
        /// <summary>标示点片段的图标。</summary>
        public static Texture2D SignalIcon;
        /// <summary>绘制条纹背景的纹理。</summary>
        public static Texture2D Stripes;

        /// <summary>结束时间指针的颜色。</summary>
        public static Color EndPointerColor = new Color(57 / 255f, 122 / 255f, 234 / 255f, 1);
        /// <summary>时间步长标记的颜色。</summary>
        public static Color TimeStepRectColor = new Color(57 / 255f, 122 / 255f, 234 / 255f, 50 / 255f);

        /// <summary>片段块的背景色。</summary>
        public static Color ClipBackColor = new Color(0.3f, 0.3f, 0.3f);

        /// <summary>片段淡入淡出区域的颜色。</summary>
        public static Color ClipBlendColor = new Color(144 / 255f, 144 / 255f, 144 / 255f, 0.5f);

        /// <summary>选中片段的高亮颜色。</summary>
        public static Color ClipSelectColor = Color.white;



        /// <summary>分隔条的宽度（像素）。</summary>
        public const int SplitterWidth = 5;
        /// <summary>右侧预留间距（像素）。</summary>
        public const int RightGapWidth = 4;
        /// <summary>工具栏高度（像素）。</summary>
        public const int ToolBarHeight = 20;
        /// <summary>播放控件高度（像素）。</summary>
        public const int PlayControlHeight = 40;
        /// <summary>相邻控件的间距（像素）。</summary>
        public const int Space = 2;
        /// <summary>单行控件的高度（像素）。</summary>
        public const int LineHeight = 26;
        /// <summary>片段底部标记条高度（像素）。</summary>
        public const int ClipBottomRectHeight = 4;
        /// <summary>片段缩放手柄的宽度（像素）。</summary>
        public const int ClipScaleRectWidth = 5;

        /// <summary>时间轴底栏高度（像素）。</summary>
        public const int BottomHeight = 16;


        /// <summary>时间轴左侧标题区域宽度。</summary>
        public static float TimelineLeftWidth
        {
            get => _timelineLeftWidth;
            set
            {
                _timelineLeftWidth = value;
                EditorPrefs.SetFloat(InitialWidthKey, value);
            }
        }

        /// <summary>左侧标题区域含间距的总宽度。</summary>
        public static float TimelineLeftTotalWidth => TimelineLeftWidth + SplitterWidth + RightGapWidth;


        /// <summary>界面可用宽度。</summary>
        public static float ScreenWidth => Screen.width / EditorGUIUtility.pixelsPerPoint;

        /// <summary>界面可用高度。</summary>
        public static float ScreenHeight => Screen.height / EditorGUIUtility.pixelsPerPoint;


        /// <summary>初始化 Styles 所需的状态。</summary>
        static Styles()
        {
            Load();
        }

        /// <summary>加载所选语言的文本目录。</summary>
        [InitializeOnLoadMethod]
        public static void Load()
        {
            BackgroundTexture = (Texture2D)Resources.Load("ActionSequenceEditor/Background");
            Logo = (Texture2D)Resources.Load("ActionSequenceEditor/Logo");
            FirstFrameIcon = (Texture2D)Resources.Load("ActionSequenceEditor/play/FirstFrame");
            LastFrameIcon = (Texture2D)Resources.Load("ActionSequenceEditor/play/LastFrame");
            NextFrameIcon = (Texture2D)Resources.Load("ActionSequenceEditor/play/NextFrame");
            PlayIcon = (Texture2D)Resources.Load("ActionSequenceEditor/play/Play");
            PrevFrameIcon = (Texture2D)Resources.Load("ActionSequenceEditor/play/PrevFrame");
            RangeIcon = (Texture2D)Resources.Load("ActionSequenceEditor/play/Range");
            PauseIcon = (Texture2D)Resources.Load("ActionSequenceEditor/play/pause");
            StopIcon = (Texture2D)Resources.Load("ActionSequenceEditor/play/stop");

            EyeIcon = EditorGUIUtility.FindTexture("animationvisibilitytoggleoff");
            LockIcon = (Texture2D)Resources.Load("ActionSequenceEditor/icon/Lock");
            CreateIcon = (Texture2D)Resources.Load("ActionSequenceEditor/icon/Create");
            MenuIcon = (Texture2D)Resources.Load("ActionSequenceEditor/icon/Menu");

            CollapsedIcon = (Texture2D)Resources.Load("ActionSequenceEditor/icon/Collapsed");
            ExpandedIcon = (Texture2D)Resources.Load("ActionSequenceEditor/icon/Expanded");

            SettingsIcon = (Texture2D)Resources.Load("ActionSequenceEditor/icon/settings");
            BackIcon = (Texture2D)Resources.Load("ActionSequenceEditor/icon/rollback");
            SaveIcon = (Texture2D)Resources.Load("ActionSequenceEditor/icon/save");
            MagnetIcon = (Texture2D)Resources.Load("ActionSequenceEditor/icon/magnet");

            TimelineTimeCursorIcon = (Texture2D)Resources.Load("ActionSequenceEditor/TimelineTimeCursor");


            TimelineEndPlaybackIcon = (Texture2D)Resources.Load("ActionSequenceEditor/TimelineEndPlayback");
            TimelineStartPlaybackIcon = (Texture2D)Resources.Load("ActionSequenceEditor/TimelineStartPlayback");

            Stripes = (Texture2D)Resources.Load("ActionSequenceEditor/Stripes");

            SignalIcon = (Texture2D)Resources.Load("ActionSequenceEditor/Signal");



            _timelineLeftWidth = EditorPrefs.GetFloat(InitialWidthKey, 240);
        }
    }
}