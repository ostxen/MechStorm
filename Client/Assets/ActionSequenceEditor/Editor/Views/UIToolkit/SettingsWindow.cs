using System;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Presentation;
using SettingsValue = ActionSequenceEditor.Application.EditorSettings;

namespace ActionSequenceEditor.Views.UIToolkit
{
    /// <summary>原生偏好控件只提交意图；失败保留待重试草稿，不改共享偏好。</summary>
    public sealed class SettingsWindow : EditorWindow, ISettingsView
    {
        /// <summary>驱动本视图的控制器。</summary>
        private SettingsPresenter presenter;
        /// <summary>当前操作共享的状态。</summary>
        private SettingsValue state;
        /// <summary>最近一次操作失败的原因。</summary>
        private Label error;
        /// <summary>当前显示的错误说明。</summary>
        private string errorMessage;
        /// <summary>可供选择的时间步长。</summary>
        private static readonly float[] Steps = { .001f, .01f, .1f };
        /// <summary>可供选择的帧率。</summary>
        private static readonly int[] Rates = { 24, 25, 30, 60 };
        /// <summary>把视图连接到对应的数据和操作。</summary>
        public void Bind(SettingsSession session)
        { presenter?.Dispose(); presenter = Composition.SettingsPresenterComposition.Create(this, session); }
        /// <summary>用当前状态刷新视图。</summary>
        public void Render(SettingsValue value) { state = value; Draw(); }
        /// <summary>向用户显示操作失败原因。</summary>
        public void ShowError(string message)
        {
            errorMessage = message;
            if (error != null) error.text = message ?? string.Empty;
        }
        /// <summary>窗口停用时解除绑定并释放状态。</summary>
        private void OnDisable() { presenter?.Dispose(); presenter = null; }
        /// <summary>为指定目标打开窗口。</summary>
        public static void ShowFor(EditorWindow owner, Func<ISettingsView, SettingsPresenter> create)
        {
            var window = CreateInstance<SettingsWindow>();
            window.presenter = create(window);
            window.ShowAsDropDown(new Rect(owner.position.xMax - 405, owner.position.y + 20, 400, 5), new Vector2(400, 310));
        }

        /// <summary>构建窗口的 UI Toolkit 控件树。</summary>
        public void CreateGUI()
        {
            if (presenter != null) Draw();
        }
        /// <summary>绘制当前界面区域。</summary>
        private void Draw()
        {
            var root = rootVisualElement; root.Clear(); root.style.paddingLeft = root.style.paddingRight = 5;
            var title = new Label(EditorText.SettingsTitle); title.style.fontSize = 22; title.style.unityFontStyleAndWeight = FontStyle.Bold; root.Add(title);
            VisualElement Box()
            {
                var box = new VisualElement(); box.style.marginTop = 4; box.style.paddingLeft = box.style.paddingRight = 4;
                box.style.paddingTop = box.style.paddingBottom = 3; box.style.backgroundColor = new Color(0, 0, 0, .15f); root.Add(box); return box;
            }
            var language = new PopupField<string>("Language", EditorText.AllLanguages.Keys.ToList(), Math.Max(0, EditorText.AllLanguages.Keys.ToList().IndexOf(EditorText.Language)));
            language.RegisterValueChangedCallback(e => { EditorText.SetLanguage(e.newValue); CreateGUI(); }); Box().Add(language);
            var timing = Box(); var mode = new EnumField(EditorText.SettingsTimeStepMode, state.TimeStepMode); timing.Add(mode);
            mode.RegisterValueChangedCallback(e => presenter.Change(timeStepMode: (TimeStepMode)e.newValue));
            if (state.TimeStepMode == TimeStepMode.Seconds)
            {
                var step = new PopupField<float>(EditorText.SettingsSnapInterval, Steps.ToList(), Math.Max(0, Array.IndexOf(Steps, state.SnapInterval)));
                step.RegisterValueChangedCallback(e => presenter.Change(snapIntervalSeconds: e.newValue)); timing.Add(step);
            }
            else
            {
                var fps = new PopupField<int>(EditorText.SettingsFrameRate, Rates.ToList(), Math.Max(0, Array.IndexOf(Rates, state.FrameRate)));
                fps.RegisterValueChangedCallback(e => presenter.Change(frameRate: e.newValue)); timing.Add(fps);
            }
            var input = Box(); var magnet = new Toggle(EditorText.SettingsMagnetSnapping) { value = state.MagnetSnapping, tooltip = EditorText.SettingsMagnetSnappingTooltip };
            magnet.RegisterValueChangedCallback(e => presenter.Change(magnetSnapping: e.newValue)); input.Add(magnet);
            var zoom = new Toggle(EditorText.SettingsScrollWheelZooms) { value = state.ScrollWheelZooms, tooltip = EditorText.SettingsScrollWheelZoomsTooltip };
            zoom.RegisterValueChangedCallback(e => presenter.Change(scrollWheelZooms: e.newValue)); input.Add(zoom);
            var save = Box(); var pathRow = new VisualElement(); pathRow.style.flexDirection = FlexDirection.Row; save.Add(pathRow);
            var path = new TextField(EditorText.SettingsSavePath) { value = state.DefaultSaveDirectory, isDelayed = true }; path.style.flexGrow = 1;
            path.RegisterValueChangedCallback(e => presenter.Change(defaultSaveDirectory: e.newValue)); pathRow.Add(path);
            pathRow.Add(new Button(() =>
            {
                var folder = EditorUtility.OpenFolderPanel(EditorText.SelectFolder, state.DefaultSaveDirectory, "");
                if (!string.IsNullOrEmpty(folder)) path.value = FileUtil.GetProjectRelativePath(folder);
            }) { text = "…" });
            var interval = new SliderInt(EditorText.SettingsAutoSaveInterval, 5, 120) { value = state.AutoSaveIntervalSeconds, showInputField = true };
            interval.RegisterValueChangedCallback(e => presenter.Change(autoSaveIntervalSeconds: e.newValue)); save.Add(interval);
            error = new Label(errorMessage ?? string.Empty) { name = "settings-error" }; root.Add(error);
        }
    }
}
