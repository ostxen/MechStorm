using ActionSequenceEditor.Model;
using ActionSequenceEditor.Presentation.Timeline;
using ActionSequenceEditor.Presentation;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ActionSequenceEditor.Views.UIToolkit
{
    /// <summary>播放与文档工具栏拥有自己的控件和同步，不访问窗口私有状态。</summary>
    internal sealed class EditorToolBar : VisualElement
    {
        /// <summary>将窗口与共享会话连接的绑定。</summary>
        private readonly Composition.WindowBinding binding;
        /// <summary>在当前宿主上下文执行操作。</summary>
        private readonly Action<Action> Run;
        /// <summary>播放区、工具栏和自定义按钮的容器。</summary>
        private readonly VisualElement transport, toolBar, toolBarExtensionContainer;
        /// <summary>切换序列来源的控件。</summary>
        private readonly ToolbarButton sourcePicker;
        /// <summary>提供最近保存时间。</summary>
        private readonly Label lastSave;
        /// <summary>切换吸附设置的按钮。</summary>
        private readonly ToolbarToggle magnet;
        /// <summary>当前自定义工具栏绑定的序列类型。</summary>
        private Type toolBarSequenceType;
        /// <summary>当前窗口的播放入口。</summary>
        private PlaybackPresenter Playback => binding.Playback;
        /// <summary>当前操作关联的序列。</summary>
        private SequencePresenter Sequence => binding.Sequence;
        /// <summary>用将窗口与共享会话连接的绑定和在当前宿主上下文执行操作初始化 EditorToolBar。</summary>
        public EditorToolBar(Composition.WindowBinding binding, Action<Action> run, Action<string> showError, Action showSettings)
        {
            this.binding = binding; Run = run;
            name = "timeline-tool-bar"; style.height = ActionSequenceEditorWindow.ToolBarHeight;
            style.flexShrink = 0; style.flexDirection = FlexDirection.Row;
            transport = new VisualElement { name = "timeline-transport" }; transport.style.flexDirection = FlexDirection.Row; transport.style.flexShrink = 0;
            void Control(string text, string hint, Action click, Texture2D icon)
            {
                var button = new ToolbarButton(() => Run(click)) { text = text, tooltip = hint };
                button.style.flexGrow = 1; button.style.flexBasis = 0; button.style.marginLeft = 0; button.style.marginRight = 0;
                button.style.height = 40;
                if (icon != null)
                {
                    button.text = ""; var image = new Image { image = icon, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                    image.style.width = Length.Percent(100); image.style.height = Length.Percent(100); button.Add(image);
                }
                transport.Add(button);
            }
            Control("‹", EditorText.BackMenuTips, () => Sequence.Invoke(SequenceIntent.Close), Styles.BackIcon);
            Control("|◀", EditorText.FirstFrame, () => Playback.Invoke(PlaybackIntent.First), Styles.FirstFrameIcon); Control("◀", EditorText.StepBackwardTips, () => Playback.Invoke(PlaybackIntent.Previous), Styles.PrevFrameIcon);
            Control("▶/■", EditorText.PlayTips, () => Playback.Invoke(PlaybackIntent.TogglePlay), Styles.PlayIcon);
            Control("Ⅱ", EditorText.PauseTips, () => Playback.Invoke(PlaybackIntent.TogglePause), Styles.PauseIcon); Control("▶|", EditorText.StepForwardTips, () => Playback.Invoke(PlaybackIntent.Next), Styles.NextFrameIcon);
            Control("▶|", EditorText.PlayForwardTips, () => Playback.Invoke(PlaybackIntent.Last), Styles.LastFrameIcon);
            Control("↔", EditorText.RangePlaybackTips, () => Playback.Invoke(PlaybackIntent.ToggleRange), Styles.RangeIcon);
            Add(transport);
            var right = new VisualElement(); right.style.flexGrow = 1; right.style.minWidth = 0; right.style.marginLeft = Styles.SplitterWidth;
            toolBar = new Toolbar { name = "timeline-document-tool-bar" }; toolBar.style.height = 20;
            sourcePicker = new ToolbarButton(() => Run(() => Sequence.Invoke(SequenceIntent.Open)))
                { text = "[]", name = "timeline-document-picker", tooltip = EditorText.OpenSequenceTooltip };
            sourcePicker.AddToClassList("unity-toolbar-menu"); toolBar.Add(sourcePicker);
            var dropdownArrow = new Label("▼") { pickingMode = PickingMode.Ignore }; dropdownArrow.style.position = Position.Absolute;
            dropdownArrow.style.right = 4; dropdownArrow.style.top = 3; dropdownArrow.style.fontSize = 8; sourcePicker.Add(dropdownArrow);
            toolBarExtensionContainer = new VisualElement { name = "timeline-tool-bar-extension" }; toolBarExtensionContainer.style.flexDirection = FlexDirection.Row; toolBar.Add(toolBarExtensionContainer);
            var spacer = new VisualElement(); spacer.style.flexGrow = 1; toolBar.Add(spacer);
            lastSave = new Label { name = "timeline-last-save" }; lastSave.style.fontSize = 11; lastSave.style.color = new Color(1, 1, 1, .3f); lastSave.style.unityTextAlign = TextAnchor.MiddleLeft; toolBar.Add(lastSave);
            ToolbarButton IconButton(string name, Texture2D texture, string hint, Action action)
            {
                var button = new ToolbarButton(() => Run(action)) { name = name, tooltip = hint }; button.style.width = 26;
                button.style.flexShrink = 0; button.Add(new Image { image = texture, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore }); toolBar.Add(button); return button;
            }
            var saveButton = IconButton("timeline-save", Styles.SaveIcon, EditorText.SaveMenuHint, () => Sequence.Invoke(SequenceIntent.Save));
            saveButton.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (evt.button != 1) return;
                var menu = new GenericDropdownMenu();
                binding.PopulateSaveMenu((label, action) => menu.AddItem(label, false, () => Run(action)));
                TimelineDropdown.DropDown(menu, saveButton.worldBound, saveButton); evt.StopPropagation();
            });
            magnet = new ToolbarToggle { name = "timeline-magnet", value = binding.CurrentSettings.MagnetSnapping, tooltip = EditorText.OpenMagnetSnappingTips };
            magnet.style.width = 26; magnet.style.flexShrink = 0; magnet.Add(new Image { image = Styles.MagnetIcon, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore });
            magnet.RegisterValueChangedCallback(e =>
            {
                binding.Settings.Change(magnetSnapping: e.newValue);
                showError(binding.SettingsError);
            }); toolBar.Add(magnet);
            IconButton("timeline-settings", Styles.SettingsIcon, EditorText.OpenSettingsTooltip, showSettings);
            right.Add(toolBar); var rulerSpace = new VisualElement(); rulerSpace.style.height = 20; right.Add(rulerSpace); Add(right);
        }
        /// <summary>序列类型改变后重建对应工具栏。</summary>
        public void RefreshSequence()
        {
                var sourceName = binding.SourceName;
                sourcePicker.text = "[" + sourceName + "]";
                sourcePicker.style.minWidth = 80;
                if (toolBarSequenceType != Sequence.SequenceType)
                {
                    toolBarSequenceType = Sequence.SequenceType; toolBarExtensionContainer.Clear();
                    var adapter = !Sequence.HasSequence ? null : CustomViewFactory.CreateToolKitBar(Sequence.SequenceType);
                    var extensionView = adapter?.CreateGUI(binding.Extensions);
                    if (extensionView != null) toolBarExtensionContainer.Add(extensionView);
                }
        }
        /// <summary>将控件同步到当前状态。</summary>
        public void Sync(float width)
        {
            transport.style.width = width;
            var playButton = transport.Children().ElementAt(3);
            playButton.tooltip = Playback.Playing ? EditorText.StopTips : EditorText.PlayTips;
            var playImage = playButton.Q<Image>(); if (playImage != null) playImage.image = Playback.Playing ? Styles.StopIcon : Styles.PlayIcon;
            foreach (var index in new[] { 3, 4, 7 })
                transport.Children().ElementAt(index).style.backgroundColor = (index == 3 ? Playback.Playing : index == 4 ? Playback.Paused : Playback.RangePlaybackEnabled) ? new Color(.22f, .38f, .55f) : StyleKeyword.Null;
            lastSave.text = string.Format(EditorText.ToolBarLastSaveTime, binding.LastSave.ToString("HH:mm:ss"));
            magnet.SetValueWithoutNotify(binding.CurrentSettings.MagnetSnapping);
        }
    }
}
