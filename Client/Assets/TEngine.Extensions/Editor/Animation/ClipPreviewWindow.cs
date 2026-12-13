using System;
using System.Collections.Generic;
using TEngine.Extensions.PlayableAnimation;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace TEngine.Extensions.Editor.Animation
{
    internal sealed class ClipPreviewWindow : EditorWindow
    {
        internal const string WindowTitle = "Animation Clips Preview";

        [SerializeField] private AnimationClipLibrary _library;
        [SerializeField] private GameObject _model;
        private AnimationClipConfig _loose;
        [SerializeField] private string _key;
        [SerializeField] private string _previousKey;
        [SerializeField] private string _nextKey;
        [SerializeField] private float _fade = 0.1f;
        [SerializeField] private float _lead = 0.35f;
        [SerializeField] private float _tail = 0.6f;
        [SerializeField] private float _nextFade = 0.1f;
        [SerializeField] private bool _showGrid = true;
        private ClipPreviewSession _session;
        private string _search = string.Empty;
        private float _speed = 1f;
        private bool _playing;
        private double _lastUpdate;
        private VisualElement _content;
        private HelpBox _status;
        private ObjectField _libraryField, _modelField, _clipField;
        private ScrollView _list;
        private IMGUIContainer _viewport;
        private VisualElement _transport;
        private DropdownField _previous, _next;
        private FloatField _leadField, _fadeField, _tailField, _nextFadeField;
        private Slider _time;
        private Label _timelineLabel;
        private Button _play;
        private Toggle _loop;
        private Toggle _manual;
        private Label _transition;
        private string _error;
        private AnimationClipConfig _target;
        private bool _suspended;
        private const string NoAction = "（无）";
        private const string ActionPrefix = "动作：";

        [MenuItem("TEngine/Animation/" + WindowTitle)]
        private static void OpenFromMenu() => Open(Selection.activeObject as AnimationClipLibrary);

        [OnOpenAsset]
        private static bool OpenLibrary(int instanceId, int line)
        {
            if (!(EditorUtility.InstanceIDToObject(instanceId) is AnimationClipLibrary library)) return false;
            Open(library);
            return true;
        }

        internal static void Open(AnimationClipLibrary library)
        {
            var window = GetWindow<ClipPreviewWindow>(WindowTitle);
            window.minSize = new Vector2(680f, 440f);
            if (library != null) window.SetLibrary(library);
            if (window._model == null && FindAnimator(Selection.activeGameObject) != null)
                window.SetModel(Selection.activeGameObject);
            window.Show();
        }

        internal static void OpenTransition(AnimationClipConfig transition)
        {
            Open(null);
            GetWindow<ClipPreviewWindow>().SetTransition(transition);
        }

        private void SetTransition(AnimationClipConfig transition)
        {
            _loose = transition;
            Configure();
        }

        private void OnEnable()
        {
            titleContent = new GUIContent(WindowTitle);
            EditorApplication.update += UpdatePlayback;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload += Release;
            if (!EditorApplication.isPlayingOrWillChangePlaymode) Configure();
        }

        private void OnDisable()
        {
            EditorApplication.update -= UpdatePlayback;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= Release;
            Release();
        }

        private void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode)
            {
                _suspended = true;
                Release();
            }
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                _suspended = false;
                Configure();
            }
            RefreshUI();
        }

        private void Release()
        {
            _playing = false;
            _session?.Dispose();
            _session = null;
        }

        private static Animator FindAnimator(GameObject model) => model == null ? null : model.GetComponentInChildren<Animator>(true);

        private void SetModel(GameObject model)
        {
            _model = model;
            Configure();
        }

        private void SetLibrary(AnimationClipLibrary library)
        {
            if (_library == library) return;
            _library = library;
            _key = null;
            _previousKey = null;
            _nextKey = null;
            _loose = null;
            if (library != null)
                foreach (var entry in library.Entries)
                    if (entry?.Clip != null && !entry.Clip.legacy)
                    {
                        _key = entry.Id.Value;
                        break;
                    }
            Configure();
        }

        private AnimationClipConfig FindEntry(string key) =>
            _library != null && _library.TryGet(new AnimationId(key), out var entry) ? entry : null;

        private void Configure()
        {
            _playing = false;
            _target = _loose == null ? FindEntry(_key) : null;
            var previous = FindEntry(_previousKey);
            var next = FindEntry(_nextKey);
            if (previous == _target) { previous = null; _previousKey = null; }
            if (next == _target) { next = null; _nextKey = null; }
            _error = _loose?.ValidationError() ?? Error(_target) ?? Error(previous) ?? Error(next);
            var config = _loose ?? _target;
            var target = _error == null ? config?.Clip : null;
            var animator = FindAnimator(_model);
            if (_session != null && (_session.Source != animator || _session.Clip != target || animator == null)) Release();
            if (_session == null && animator != null && target != null && !_suspended && !EditorApplication.isPlayingOrWillChangePlaymode)
                _session = new ClipPreviewSession(animator, target);
            bool manual = _manual?.value == true;
            _session?.Configure(target != null ? config : null, _target?.Id, previous, next, _lead, _tail,
                manual ? _fade : null, manual ? _nextFade : null);
            RefreshUI();
            _viewport?.MarkDirtyRepaint();
        }

        private static string Error(AnimationClipConfig entry)
        {
            var error = entry?.BindingError();
            return error == null ? null : $"{entry.Id.Value}：{error}";
        }

        private void UpdatePlayback()
        {
            if (_playing && _session != null)
            {
                var now = EditorApplication.timeSinceStartup;
                _playing = _session.Tick((float)Math.Min(0.1d, now - _lastUpdate) * _speed);
                _lastUpdate = now;
                RefreshTime();
                _viewport?.MarkDirtyRepaint();
            }
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            root.style.paddingLeft = root.style.paddingRight = 8;
            root.style.paddingTop = root.style.paddingBottom = 6;
            _status = new HelpBox(string.Empty, HelpBoxMessageType.Info);
            root.Add(_status);
            _content = new VisualElement { style = { flexGrow = 1 } };
            root.Add(_content);
            BuildSources();
            var grid = new Toggle("地面网格") { name = "ground-grid-toggle", tooltip = "显示 Unity 原生动画预览地面及其阴影。" };
            grid.SetValueWithoutNotify(_showGrid);
            grid.RegisterValueChangedCallback(evt =>
            {
                _showGrid = evt.newValue;
                _viewport?.MarkDirtyRepaint();
            });
            _content.Add(grid);
            BuildViewport();
            BuildTimeline();
            RefreshUI();
        }

        private void BuildSources()
        {
            _libraryField = new ObjectField("动作库") { objectType = typeof(AnimationClipLibrary), allowSceneObjects = false };
            _libraryField.RegisterValueChangedCallback(evt => SetLibrary((AnimationClipLibrary)evt.newValue));
            _content.Add(_libraryField);
            var modelRow = Row();
            _modelField = new ObjectField("模型 / 场景对象") { objectType = typeof(GameObject), style = { flexGrow = 1 } };
            _modelField.RegisterValueChangedCallback(evt => SetModel((GameObject)evt.newValue));
            modelRow.Add(_modelField);
            modelRow.Add(new Button(() => SetModel(Selection.activeGameObject)) { text = "使用选中对象" });
            _content.Add(modelRow);
            _clipField = new ObjectField("临时 Clip") { objectType = typeof(AnimationClip), allowSceneObjects = false };
            _clipField.RegisterValueChangedCallback(evt =>
            {
                SetTransition(evt.newValue is AnimationClip clip ? new AnimationClipConfig(clip) : null);
            });
            _content.Add(_clipField);
        }

        private void BuildViewport()
        {
            var row = Row();
            row.style.flexGrow = 1;
            row.style.minHeight = 120;
            var sidebar = new VisualElement { style = { width = 205, flexShrink = 0, marginRight = 6 } };
            var search = new ToolbarSearchField { name = "clip-search" };
            search.SetValueWithoutNotify(_search);
            search.RegisterValueChangedCallback(evt =>
            {
                _search = evt.newValue;
                RefreshList();
            });
            sidebar.Add(search);
            _list = new ScrollView { name = "clip-list", style = { flexGrow = 1 } };
            sidebar.Add(_list);
            row.Add(sidebar);
            _viewport = new IMGUIContainer(DrawViewport) { name = "clip-viewport", focusable = true,
                style = { flexGrow = 1, minWidth = 0 } };
            row.Add(_viewport);
            _content.Add(row);
        }

        private void DrawViewport()
        {
            var rect = new Rect(Vector2.zero, _viewport.contentRect.size);
            if (rect.width < 2 || rect.height < 2) return;
            var evt = Event.current;
            if (_session == null) return;
            if (evt.type == EventType.MouseDown && rect.Contains(evt.mousePosition)) _viewport.Focus();
            var wasUsed = evt.type == EventType.Used;
            _session.Draw(rect, _showGrid);
            if (!wasUsed && evt.type == EventType.Used) _viewport.MarkDirtyRepaint();
        }

        private bool Matches(AnimationClipConfig entry) => string.IsNullOrEmpty(_search) ||
            (entry.Id.Value ?? string.Empty).IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0 ||
            entry.Clip.name.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0;

        private void RefreshList()
        {
            _list.Clear();
            if (_library == null) return;
            foreach (var entry in _library.Entries)
            {
                if (entry?.Clip == null || !Matches(entry)) continue;
                var button = new Button(() =>
                {
                    _key = entry.Id.Value;
                    _loose = null;
                    Configure();
                })
                {
                    text = (_loose == null && _key == entry.Id.Value ? "● " : "") + entry.Id.Value,
                    tooltip = $"{entry.Clip.name} · {entry.Defaults.WrapMode}"
                };
                button.SetEnabled(!entry.Clip.legacy);
                _list.Add(button);
            }
        }

        private static VisualElement Row() => new VisualElement { style = { flexDirection = FlexDirection.Row } };

        private void BuildTimeline()
        {
            var settings = Row();
            _manual = new Toggle("手动覆盖淡入") { name = "manual-fade" };
            _manual.RegisterValueChangedCallback(_ => Configure());
            settings.Add(_manual);
            settings.Add(new Button(Configure) { text = "重读配置" });
            _transition = new Label { name = "resolved-transition" };
            settings.Add(_transition);
            _content.Add(settings);
            _content.Add(BuildContextRow("前置动作", "previous-action", key => _previousKey = key,
                out _previous, out _leadField, out _fadeField, value => _lead = value, value => _fade = value));
            _content.Add(BuildContextRow("后续动作", "next-action", key => _nextKey = key,
                out _next, out _tailField, out _nextFadeField, value => _tail = value, value => _nextFade = value));
            _transport = new VisualElement();
            _content.Add(_transport);
            var row = Row();
            _transport.Add(row);
            _play = new Button(TogglePlayback) { name = "clip-play" };
            row.Add(_play);
            row.Add(new Button(() => Seek(0f)) { text = "起点" });
            row.Add(new Button(() => { Seek(0f); TogglePlayback(); }) { text = "重播过渡", name = "replay-fade" });
            _loop = new Toggle("循环整段");
            _loop.RegisterValueChangedCallback(evt => { if (_session != null) _session.Loop = evt.newValue; });
            row.Add(_loop);
            var speed = new Slider("倍率", 0.1f, 2f) { showInputField = true, style = { flexGrow = 1 } };
            speed.SetValueWithoutNotify(_speed);
            speed.RegisterValueChangedCallback(evt => _speed = evt.newValue);
            row.Add(speed);
            row.Add(new Button(() =>
            {
                _session?.ResetView();
                _viewport.MarkDirtyRepaint();
            }) { text = "重置视角" });
            _time = new Slider("时间（秒）") { name = "clip-time", showInputField = true };
            _time.RegisterValueChangedCallback(evt => Seek(evt.newValue));
            _transport.Add(_time);
            _timelineLabel = new Label { name = "clip-timeline-label" };
            _transport.Add(_timelineLabel);
        }

        private VisualElement BuildContextRow(string label, string name, Action<string> select,
            out DropdownField dropdown, out FloatField duration, out FloatField fade, Action<float> setDuration, Action<float> setFade)
        {
            var row = Row();
            dropdown = new DropdownField(label) { name = name, style = { flexGrow = 1 } };
            dropdown.RegisterValueChangedCallback(evt =>
            {
                select(evt.newValue == NoAction ? null : evt.newValue.Substring(ActionPrefix.Length));
                Configure();
            });
            row.Add(dropdown);
            duration = AddTimeField(row, "时长", 0.05f, 3f, setDuration);
            fade = AddTimeField(row, "淡入", 0f, 2f, setFade);
            return row;
        }

        private FloatField AddTimeField(VisualElement row, string label, float min, float max, Action<float> set)
        {
            var field = new FloatField(label) { isDelayed = true, style = { width = 90 } };
            field.labelElement.style.minWidth = 34;
            field.RegisterValueChangedCallback(evt =>
            {
                if (!float.IsNaN(evt.newValue)) set(Mathf.Clamp(evt.newValue, min, max));
                Configure();
            });
            row.Add(field);
            return field;
        }

        private void RefreshUI()
        {
            if (_content == null) return;
            var inPlay = _suspended || EditorApplication.isPlayingOrWillChangePlaymode;
            _content.SetEnabled(!inPlay);
            _status.text = inPlay ? "仅在编辑态预览，不接管 Play Mode 实例。" :
                _error ?? (_session == null ? "请选择包含 Animator 的模型。" : string.Empty);
            _status.style.display = _status.text.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            _libraryField.SetValueWithoutNotify(_library);
            _modelField.SetValueWithoutNotify(_model);
            _clipField.SetValueWithoutNotify(_loose?.Clip);
            RefreshList();
            var choices = new List<string> { NoAction };
            if (_library != null)
                foreach (var entry in _library.Entries)
                    if (entry?.Clip != null && entry != _target &&
                        !entry.Clip.legacy && !string.IsNullOrEmpty(entry.Id.Value))
                        choices.Add(ActionPrefix + entry.Id.Value);
            var incoming = (_loose ?? _target)?.Defaults.ResolveFade(new AnimationId(_previousKey)) ?? default;
            var outgoing = FindEntry(_nextKey)?.Defaults.ResolveFade(_target?.Id) ?? default;
            if (!_manual.value) { _fade = incoming.Duration; _nextFade = outgoing.Duration; }
            _transition.text = (_previousKey == null ? "" : $"  进入 {_fade:0.###}s {incoming.Curve}") +
                (_nextKey == null ? "" : $"  离开 {_nextFade:0.###}s {outgoing.Curve}");
            RefreshContext(_previous, choices, _previousKey, _leadField, _fadeField, _lead, _fade);
            RefreshContext(_next, choices, _nextKey, _tailField, _nextFadeField, _tail, _nextFade);
            _transport.SetEnabled(_session?.Duration > 0f);
            _loop.SetValueWithoutNotify(_session?.Loop == true);
            _time.SetValueWithoutNotify(0f);
            _time.highValue = _session?.Duration ?? 0f;
            RefreshTime();
        }

        private void RefreshContext(DropdownField field, List<string> choices, string key,
            FloatField durationField, FloatField fadeField, float duration, float fade)
        {
            field.choices = choices;
            var choice = ActionPrefix + key;
            var selected = choices.Contains(choice);
            field.SetValueWithoutNotify(selected ? choice : NoAction);
            durationField.SetValueWithoutNotify(duration);
            fadeField.SetValueWithoutNotify(fade);
            durationField.SetEnabled(selected);
            fadeField.SetEnabled(selected && _manual.value);
        }

        private void TogglePlayback()
        {
            if (!_playing && _session.Time >= _session.Duration) _session.Seek(0f);
            _lastUpdate = EditorApplication.timeSinceStartup;
            _playing = !_playing;
            RefreshTime();
        }

        private void Seek(float time)
        {
            if (_session == null) return;
            _playing = false;
            _session.Seek(time);
            RefreshTime();
            _viewport?.MarkDirtyRepaint();
        }

        private void RefreshTime()
        {
            _play.text = _playing ? "暂停" : "播放";
            _time.SetValueWithoutNotify(_session?.Time ?? 0f);
            _timelineLabel.text = _session == null || _session.Duration <= 0f ? string.Empty :
                $"{_session.Time:F2} / {_session.Duration:F2} 秒    |    目标 {_session.TargetStart:F2}–{_session.TargetEnd:F2} 秒" +
                $"    |    权重  前 {_session.PreviousWeight:F2}   目标 {_session.TargetWeight:F2}   后 {_session.NextWeight:F2}";
        }
    }
}
