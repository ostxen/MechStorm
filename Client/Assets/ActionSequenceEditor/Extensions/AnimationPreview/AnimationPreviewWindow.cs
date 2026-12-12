using System;
using ActionSequenceEditor.Presentation;
using UnityEditor;
using UnityEngine;

namespace ActionSequenceEditor.AnimationPreview
{
    /// <summary>窗口只接收快照和资源解析结果，不持有作者文档或第二个播放时钟。</summary>
    public class AnimationPreviewWindow : EditorWindow
    {
        private static readonly Vector3 InitialView = new Vector3(12, 160, 1);
        private Vector3 _view = InitialView;
        private bool _grid = true;
        private GameObject _model;
        private Func<SequenceViewSnapshot, SequenceNodeSnapshot> _activeClip;
        private Func<SequenceNodeSnapshot, AnimationClip> _resolve;
        private (long Version, float Time, bool Editing) _last;
        private AnimationPreviewStage _stage;
        private string _error;
        protected SequenceViewContext Context { get; private set; }
        public Animator PreviewAnimator => _stage?.Animator;

        /// <summary>自定义工具栏只需提供片段选择与资源解析，模型由用户在窗口中选择。</summary>
        public static void ShowFor(SequenceViewContext context, Func<SequenceViewSnapshot, SequenceNodeSnapshot> activeClip,
            Func<SequenceNodeSnapshot, AnimationClip> resolve, GameObject model = null)
        {
            var window = GetWindow<AnimationPreviewWindow>("动画预览");
            window._model = model;
            window.BindSource(context, activeClip, resolve);
        }

        protected void BindSource(SequenceViewContext context, Func<SequenceViewSnapshot, SequenceNodeSnapshot> activeClip,
            Func<SequenceNodeSnapshot, AnimationClip> resolve)
        {
            Release();
            Context = context;
            _activeClip = activeClip;
            _resolve = resolve;
            minSize = new Vector2(300, 240);
            Repaint();
        }

        protected virtual GameObject DrawModelPicker()
        {
            GUILayout.Label("模型", GUILayout.Width(32));
            _model = (GameObject)EditorGUILayout.ObjectField(_model, typeof(GameObject), false, GUILayout.MinWidth(80));
            return _model;
        }

        protected virtual string Caption(SequenceNodeSnapshot node, AnimationClip clip) => clip.name;
        protected virtual void Assemble(Animator copy, SequenceNodeSnapshot node) { }
        protected virtual void DrawFooter(SequenceViewSnapshot state, SequenceNodeSnapshot node, FrameGrid grid) { }

        protected void OnEnable() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        protected void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            Context = null;
            _activeClip = null;
            _resolve = null;
            Release();
        }

        protected void OnProjectChange() { Release(); Repaint(); }
        private void OnPlayModeChanged(PlayModeStateChange state) { Release(); Repaint(); }

        private void Release()
        {
            _stage?.Dispose();
            _stage = null;
            _error = null;
        }

        protected void Update()
        {
            if (Context == null || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var next = Context.Status;
            if (next == _last && !next.Editing) return;
            if (next.Version != _last.Version && (next.Version < 0 || _error != null)) Release();
            _last = next;
            Repaint();
        }

        protected void OnGUI()
        {
            var state = EditorApplication.isPlayingOrWillChangePlaymode ? null : Context?.Capture();
            var node = state == null ? null : _activeClip(state);
            if (node == null)
            {
                Release();
                EditorGUILayout.HelpBox(state?.Type == null ? "请在编辑模式从序列工具栏打开预览。" : "请把播放头移动到启用的动画片段内。", MessageType.Info);
                return;
            }
            GameObject model;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EditorGUI.BeginChangeCheck();
                model = DrawModelPicker();
                if (EditorGUI.EndChangeCheck()) Release();
                _grid = GUILayout.Toggle(_grid, "网格", EditorStyles.toolbarButton, GUILayout.Width(42));
                if (GUILayout.Button("重置视角", EditorStyles.toolbarButton, GUILayout.Width(66))) _view = InitialView;
            }
            var clip = _resolve(node);
            if (!model || !clip)
            {
                Release();
                EditorGUILayout.HelpBox(!model ? "请选择预览模型。" : "找不到当前动画，请在片段属性中检查资源。", MessageType.Warning);
                return;
            }
            if (_stage != null && (_stage.Clip != clip || _stage.Model != model)) Release();
            if (_stage == null && _error == null)
            {
                try { _stage = new AnimationPreviewStage(model, clip, copy => Assemble(copy, node)); }
                catch (InvalidOperationException ex) { _error = ex.Message; }
            }
            if (_error != null)
            {
                EditorGUILayout.HelpBox(_error, MessageType.Warning);
                if (GUILayout.Button("重新加载")) { Release(); Repaint(); }
                return;
            }
            var grid = new FrameGrid(node.Start, Mathf.Min(node.Length, clip.length), clip.frameRate);
            var rect = GUILayoutUtility.GetRect(1, 1, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type == EventType.Repaint) _stage.Seek(state.Time - node.Start);
            _stage.Draw(rect, ref _view, _grid);
            if (Event.current.type == EventType.Repaint)
            {
                Overlay(rect, rect.y + 6, Caption(node, clip), $"{grid.Rate:0.##} FPS");
                Overlay(rect, rect.yMax - 26, $"{state.Time:0.000000} s", $"{grid.FrameAt(state.Time)} / {grid.Last} 帧");
            }
            DrawFooter(state, node, grid);
            if (GUI.changed) Repaint();
        }

        private static void Overlay(Rect rect, float y, string left, string right)
        {
            var style = EditorStyles.whiteMiniLabel;
            var width = style.CalcSize(new GUIContent(right)).x + 10;
            var a = new Rect(rect.x + 6, y, Mathf.Min(rect.width - width - 24, style.CalcSize(new GUIContent(left)).x + 10), 20);
            var b = new Rect(rect.xMax - width - 6, y, width, 20);
            var shade = new Color(0, 0, 0, .52f);
            EditorGUI.DrawRect(a, shade); EditorGUI.DrawRect(b, shade);
            a.xMin += 4; b.xMin += 4;
            GUI.Label(a, left, style); GUI.Label(b, right, style);
        }
    }
}
