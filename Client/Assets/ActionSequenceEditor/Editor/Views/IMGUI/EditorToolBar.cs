using UnityEditor;
using UnityEngine;
using ActionSequenceEditor.Presentation;

namespace ActionSequenceEditor.Views.IMGUI
{
    /// <summary>工具栏只绘制绑定的文档与播放Presenter，不加入全局视图注册表。</summary>
    public sealed class EditorToolBar
    {
        /// <summary>将窗口与共享会话连接的绑定。</summary>
        private readonly Composition.WindowBinding binding;
        /// <summary>当前窗口的时间轴视口状态。</summary>
        private readonly Presentation.Timeline.TimelineWorkspace Workspace;
        /// <summary>预览对象的显示位置。</summary>
        private Rect Position;
        /// <summary>当前窗口的播放入口。</summary>
        private PlaybackPresenter Playback => binding.Playback;
        /// <summary>自定义工具栏按钮的外观。</summary>
        private GUIStyle _customToolBarButtonStyle;
        /// <summary>序列文档相关操作的工具栏。</summary>
        private SequenceToolBar sequenceToolBar;
        /// <summary>用将窗口与共享会话连接的绑定和本窗口独立维护的视口状态初始化 EditorToolBar。</summary>
        public EditorToolBar(Composition.WindowBinding binding, Presentation.Timeline.TimelineWorkspace workspace)
        { this.binding = binding; Workspace = workspace; sequenceToolBar = new SequenceToolBar(binding); }

        /// <summary>绘制当前 IMGUI 界面并处理输入。</summary>
        public void OnGUI(Rect rect)
        {
            Position = rect;
            var color = GUI.color;
            try { DrawPlayControl(); DrawSequenceToolBar(); }
            finally { GUI.color = color; }
        }

        #region Play control

        /// <summary>控制按钮的宽度（像素）。</summary>
        private float _buttonWidth = 30;

        /// <summary>绘制预览播放控件。</summary>
        private void DrawPlayControl()
        {
            if (_customToolBarButtonStyle == null)
            {
                _customToolBarButtonStyle = new GUIStyle(EditorStyles.toolbarButton)
                {
                    fixedHeight = 20
                };
            }

            var rect = new Rect(0, 0, Workspace.LeftWidth, 20);
            GUILayout.BeginArea(rect);

            _buttonWidth = rect.width / 8;

            GUILayout.BeginHorizontal(EditorStyles.toolbar);

            if (DrawButton(Styles.BackIcon, EditorText.BackMenuTips))
            {
                binding.Sequence.Invoke(SequenceIntent.Close);
            }

            if (DrawButton(Styles.FirstFrameIcon, EditorText.FirstFrame))
            {
                Playback.Invoke(PlaybackIntent.First);
            }

            if (DrawButton(Styles.PrevFrameIcon, EditorText.StepBackwardTips))
            {
                Playback.Invoke(PlaybackIntent.Previous);
            }

            EditorGUI.BeginChangeCheck();

            DrawToggle(Playback.Playing, Playback.Playing ? Styles.StopIcon : Styles.PlayIcon,
                Playback.Playing ? EditorText.StopTips : EditorText.PlayTips);
            if (EditorGUI.EndChangeCheck())
            {
                Playback.Invoke(PlaybackIntent.TogglePlay);
            }

            EditorGUI.BeginChangeCheck();
            DrawToggle(Playback.Paused, Styles.PauseIcon, EditorText.PauseTips);
            if (EditorGUI.EndChangeCheck())
            {
                Playback.Invoke(PlaybackIntent.TogglePause);
            }

            if (DrawButton(Styles.NextFrameIcon, EditorText.StepForwardTips))
            {
                Playback.Invoke(PlaybackIntent.Next);
            }

            if (DrawButton(Styles.LastFrameIcon, EditorText.PlayForwardTips))
            {
                Playback.Invoke(PlaybackIntent.Last);
            }

            EditorGUI.BeginChangeCheck();
            DrawToggle(Playback.RangePlaybackEnabled, Styles.RangeIcon, EditorText.RangePlaybackTips);
            if (EditorGUI.EndChangeCheck()) Playback.Invoke(PlaybackIntent.ToggleRange);

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            var grid = Playback.Frames;
            var frame = grid.FrameAt(Playback.Time);
            EditorGUI.BeginChangeCheck();
            var input = EditorGUI.DelayedIntField(new Rect(3, 21, 44, 18), frame);
            if (EditorGUI.EndChangeCheck()) Playback.SeekFrame(input);
            GUI.Label(new Rect(50, 20, rect.width - 93, 20), $"/ {grid.Last}   {Playback.Time:F6} s", EditorStyles.miniLabel);
            if (GUI.Button(new Rect(rect.width - 41, 20, 40, 20), Playback.ShowFrames ? "帧" : "秒", EditorStyles.toolbarDropDown))
                Playback.ShowFrames = !Playback.ShowFrames;
        }

        /// <summary>绘制可点击的工具栏按钮。</summary>
        private bool DrawButton(Texture image, string tooltip)
        {
            return GUILayout.Button(new GUIContent(image, tooltip),
                _customToolBarButtonStyle, GUILayout.Width(_buttonWidth));
        }

        /// <summary>绘制可切换的工具栏按钮。</summary>
        private bool DrawToggle(bool value, Texture image, string tooltip)
        {
            return GUILayout.Toggle(value, new GUIContent(image, tooltip), _customToolBarButtonStyle,
                GUILayout.Width(_buttonWidth));
        }

        #endregion

        #region Sequence ToolBar

        /// <summary>本次绘制的工具栏边界。</summary>
        private Rect _toolBarRect;

        /// <summary>绘制文档操作和自定义工具栏。</summary>
        private void DrawSequenceToolBar()
        {
            var gap = Workspace.LeftWidth + Styles.SplitterWidth;
            _toolBarRect = new Rect(Position.x + gap, Position.y,
                Position.width - gap,
                Position.height - Styles.ToolBarHeight);

            GUILayout.BeginArea(_toolBarRect);
            sequenceToolBar.OnGUI(_toolBarRect.width);
            GUILayout.EndArea();


            GUI.color = Color.black.WithAlpha(0.2f);
            GUI.DrawTexture(new Rect(_toolBarRect.x, _toolBarRect.y + _toolBarRect.height, _toolBarRect.width, 1),
                Styles.WhiteTexture);
        }

        #endregion
    }
}