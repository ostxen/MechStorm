using System.Linq;
using UnityEditor;
using UnityEngine;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Presentation;
using SettingsValue = ActionSequenceEditor.Application.EditorSettings;

namespace ActionSequenceEditor.Views.IMGUI
{
    /// <summary>原生弹窗只绘制偏好快照，经Presenter提交实际变化。</summary>
    public class SettingsWindow : PopupWindowContent, ISettingsView
    {
        /// <summary>决定窗口初始大小和位置的矩形。</summary>
        private static Rect _myRect;
        /// <summary>是否为打开窗口后的首次绘制。</summary>
        private bool firstPass = true;
        /// <summary>驱动本视图的控制器。</summary>
        private SettingsPresenter presenter;
        /// <summary>当前操作共享的状态。</summary>
        private SettingsValue state;
        /// <summary>最近一次操作失败的原因。</summary>
        private string error;
        /// <summary>可供选择的时间步长。</summary>
        private static readonly float[] Steps = { .001f, .01f, .1f };
        /// <summary>可供选择的帧率。</summary>
        private static readonly int[] Rates = { 24, 25, 30, 60 };
        /// <summary>把视图连接到对应的数据和操作。</summary>
        public void Bind(SettingsSession session)
        { presenter?.Dispose(); presenter = Composition.SettingsPresenterComposition.Create(this, session); }
        /// <summary>用当前状态刷新视图。</summary>
        public void Render(SettingsValue value) { state = value; editorWindow?.Repaint(); }
        /// <summary>向用户显示操作失败原因。</summary>
        public void ShowError(string message) { error = message; editorWindow?.Repaint(); }
        /// <summary>窗口打开时初始化界面。</summary>
        public override void OnOpen() { }
        /// <summary>窗口关闭时解除面板绑定。</summary>
        public override void OnClose() { presenter?.Dispose(); presenter = null; }

        /// <summary>打开窗口并显示当前内容。</summary>
        public static void Show(Rect rect, System.Func<ISettingsView, SettingsPresenter> create)
        {
            _myRect = rect;
            var window = new SettingsWindow(); window.presenter = create(window);
            PopupWindow.Show(new Rect(rect.x, rect.y, 0, 0), window);
        }

        /// <summary>计算弹窗所需的尺寸。</summary>
        public override Vector2 GetWindowSize()
        {
            return new Vector2(_myRect.width, _myRect.height);
        }

        /// <summary>绘制当前 IMGUI 界面并处理输入。</summary>
        public override void OnGUI(Rect rect)
        {
            var color = GUI.color;
            try { DrawPreferences(); }
            finally { GUI.color = color; }
        }

        /// <summary>控件只提交用户变化，首次绘制不改写偏好。</summary>
        private void DrawPreferences()
        {
            if (presenter == null) return;
            GUILayout.BeginVertical("box");
            GUI.color = new Color(0, 0, 0, 0.3f);

            GUILayout.BeginHorizontal(IMGUIStyles.HeaderBoxStyle);
            GUI.color = Color.white;
            GUILayout.Label($"<size=22><b>{EditorText.SettingsTitle}</b></size>");
            GUILayout.EndHorizontal();
            GUILayout.Space(2);

            GUILayout.BeginVertical("box");
            var lan = EditorGUIControls.CleanPopup<string>("Language", EditorText.Language,
                EditorText.AllLanguages.Keys.ToList());
            if (lan != EditorText.Language)
            {
                EditorText.SetLanguage(lan);
            }

            GUILayout.EndVertical();

            GUILayout.BeginVertical("box");
            var mode = (TimeStepMode)EditorGUILayout.EnumPopup(EditorText.SettingsTimeStepMode, state.TimeStepMode);
            if (mode != state.TimeStepMode) presenter.Change(timeStepMode: mode);
            if (state.TimeStepMode == TimeStepMode.Seconds)
            {
                var step = EditorGUIControls.CleanPopup<float>(EditorText.SettingsSnapInterval, state.SnapInterval, Steps.ToList());
                if (step != state.SnapInterval) presenter.Change(snapIntervalSeconds: step);
            }
            else
            {
                var fps = EditorGUIControls.CleanPopup<int>(EditorText.SettingsFrameRate, state.FrameRate, Rates.ToList());
                if (fps != state.FrameRate) presenter.Change(frameRate: fps);
            }

            GUILayout.EndVertical();

            GUILayout.BeginVertical("box");
            var magnet =
                EditorGUILayout.Toggle(new GUIContent(EditorText.SettingsMagnetSnapping, EditorText.SettingsMagnetSnappingTooltip),
                    state.MagnetSnapping);
            if (magnet != state.MagnetSnapping) presenter.Change(magnetSnapping: magnet);
            var wheel =
                EditorGUILayout.Toggle(
                    new GUIContent(EditorText.SettingsScrollWheelZooms, EditorText.SettingsScrollWheelZoomsTooltip),
                    state.ScrollWheelZooms);
            if (wheel != state.ScrollWheelZooms) presenter.Change(scrollWheelZooms: wheel);
            GUILayout.EndVertical();

            GUILayout.BeginVertical("box");

            var path = EditorGUIControls.GUILayoutGetFolderPath(EditorText.SettingsSavePath, EditorText.SettingsSavePathTooltip, state.DefaultSaveDirectory, true);
            if (path != state.DefaultSaveDirectory) presenter.Change(defaultSaveDirectory: path);

            EditorGUI.BeginChangeCheck();
            var interval = EditorGUILayout.IntSlider(
                new GUIContent(EditorText.SettingsAutoSaveInterval, EditorText.SettingsAutoSaveIntervalTooltip), state.AutoSaveIntervalSeconds, 5,
                120);
            if (EditorGUI.EndChangeCheck()) presenter.Change(autoSaveIntervalSeconds: interval);
            GUILayout.EndVertical();


            GUILayout.EndVertical();

            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);

            if (firstPass || Event.current.type == EventType.Repaint)
            {
                firstPass = false;
                _myRect.height = GUILayoutUtility.GetLastRect().yMax + 5;
            }
        }
    }
}