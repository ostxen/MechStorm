using System;
using System.Collections.Generic;
using MechStorm.Presentation.Units;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Record = MechStorm.DamageText.Editor.DamageTextPlayback.Record;

namespace MechStorm.DamageText.Editor
{
    /// <summary>仅编辑内存中的样式副本，渲染与当前打开的场景隔离。</summary>
    public sealed class DamageTextPreviewWindow : EditorWindow
    {
        private const string PreviewFont = "Assets/Layer Lab/GUI Pro-FantasyRPG/ResourcesData/Fonts/Alata-Regular SDF.asset";
        private static readonly int[] Bursts = { 100, 150, 350, 500, 1000 };
        private int _damage = 1500, _targets = 9, _hits = 14, _speed = 1, _emphasisEvery;
        private float _interval = 0.08f;
        private bool _duplicates, _paused;
        private double _lastUpdate;
        private Vector2 _scroll;
        private Scene _scene;
        private Camera _camera;
        private Canvas _canvas;
        private DamageTextStyles _asset, _styles;
        private SerializedObject _fields;
        private BattleDamageTextPresenter _presenter;
        private BattleComboPresenter _summary;
        private string _error;
        public DamageTextPlayback Playback { get; private set; }
        public RenderTexture Preview { get; private set; }

        [MenuItem("MechStorm/Battle/Damage Text Preview")]
        private static void Open() => GetWindow<DamageTextPreviewWindow>("伤害飘字预览").Show();

        private void OnEnable()
        {
            minSize = new Vector2(720, 410);
            _scene = EditorSceneManager.NewPreviewScene();
            var root = new GameObject("Damage preview", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(root, _scene);
            var cameraObject = new GameObject("Preview camera");
            SceneManager.MoveGameObjectToScene(cameraObject, _scene);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.scene = _scene;
            _camera.transform.position = Vector3.back * 10;
            _camera.orthographic = true;
            _camera.orthographicSize = 270;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.045f, 0.07f, 0.11f);
            Preview = new RenderTexture(960, 540, 24) { hideFlags = HideFlags.HideAndDontSave };
            _camera.targetTexture = Preview;
            _canvas = root.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.worldCamera = _camera;
            _canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
            ((RectTransform)root.transform).sizeDelta = new Vector2(960, 540);
            ResetStyles();
        }

        private void ResetStyles()
        {
            ClearPreview();
            _fields?.Dispose();
            if (_styles) DestroyImmediate(_styles);
            _styles = _asset ? Instantiate(_asset) : CreateInstance<DamageTextStyles>();
            _styles.hideFlags = HideFlags.HideAndDontSave;
            if (!_asset) _styles.Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PreviewFont);
            _fields = new SerializedObject(_styles);
        }

        private void OnDisable()
        {
            ReleasePresenters();
            _fields?.Dispose();
            _fields = null;
            if (_styles) DestroyImmediate(_styles);
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
            if (Preview) DestroyImmediate(Preview);
        }

        private void OnGUI()
        {
            using var row = new EditorGUILayout.HorizontalScope();
            using (var panel = new EditorGUILayout.ScrollViewScope(_scroll, GUILayout.Width(290)))
            {
                _scroll = panel.scrollPosition;
                EditorGUILayout.LabelField("模拟输入", EditorStyles.boldLabel);
                _damage = Mathf.Max(0, EditorGUILayout.IntField("每条实际伤害", _damage));
                _targets = EditorGUILayout.IntSlider("目标数", _targets, 1, 25);
                _hits = EditorGUILayout.IntSlider("命中段数", _hits, 1, 40);
                _interval = EditorGUILayout.Slider("段间隔（秒）", _interval, 0, 1);
                _speed = EditorGUILayout.IntSlider("倍速", _speed, 1, 3);
                _emphasisEvery = EditorGUILayout.IntSlider("每 N 条强调（0 关闭）", _emphasisEvery, 0, 10);
                _duplicates = EditorGUILayout.Toggle("重复投递每条记录", _duplicates);
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("样式副本 · 修改后重新播放", EditorStyles.boldLabel);
                EditorGUI.BeginChangeCheck();
                _asset = (DamageTextStyles)EditorGUILayout.ObjectField("配置来源", _asset, typeof(DamageTextStyles), false);
                if (EditorGUI.EndChangeCheck() | GUILayout.Button("重置临时样式")) ResetStyles();
                _fields.Update();
                foreach (string field in new[] { "Font", "FontSize", "Normal", "Emphasis" })
                    EditorGUILayout.PropertyField(_fields.FindProperty(field), true);
                if (_fields.ApplyModifiedPropertiesWithoutUndo()) ClearPreview();
            }
            using var main = new EditorGUILayout.VerticalScope();
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("单击", EditorStyles.toolbarButton)) Play(1, 1, 0);
                if (GUILayout.Button("单体多段", EditorStyles.toolbarButton)) Play(1, _hits, _interval);
                if (GUILayout.Button("范围播放", EditorStyles.toolbarButton)) PlayRange();
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(_paused ? "继续" : "暂停", EditorStyles.toolbarButton)) SetPaused(!_paused);
                if (GUILayout.Button("清空", EditorStyles.toolbarButton)) ClearPreview();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("同帧发射", GUILayout.Width(60));
                foreach (int count in Bursts)
                    if (GUILayout.Button(count.ToString())) Play(25, count / 25, 0);
            }
            if (_error != null) EditorGUILayout.HelpBox(_error, MessageType.Error);
            var rect = GUILayoutUtility.GetRect(100, 100, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type == EventType.Repaint) GUI.DrawTexture(rect, Preview, ScaleMode.ScaleToFit, false);
            var p = Playback;
            EditorGUILayout.LabelField($"生成 {p?.Generated ?? 0}    活动 {p?.Active ?? 0}    峰值 {p?.Peak ?? 0}    回收 {p?.Retired ?? 0}");
            EditorGUILayout.LabelField($"去重 {p?.Duplicates ?? 0}    丢失 {p?.Lost ?? 0}    连击 {p?.Combo ?? 0}    总伤害 {p?.Total ?? 0}");
        }

        public void PlayRange() => Play(_targets, _hits, _interval);

        private void Play(int targets, int hits, double interval)
        {
            _error = null;
            if (!_styles.Font || !_styles.Font.HasCharacters("0123456789"))
            {
                _error = "请选择包含 0 到 9 的 TMP 数字字体。";
                return;
            }
            if (_presenter == null)
            {
                _presenter = new BattleDamageTextPresenter(_camera, _canvas, _styles);
                var captions = AssetDatabase.LoadAssetAtPath<Font>("Assets/AssetRaw/Fonts/SourceHanSansSC-Regular.otf");
                _summary = new BattleComboPresenter(_canvas, _styles.Font, captions);
                Playback = new DamageTextPlayback(_presenter, _styles, _summary);
            }
            var records = new List<Record>(targets * hits);
            for (int hit = 0; hit < hits; hit++)
            {
                for (int target = 0; target < targets; target++)
                {
                    var record = new Record(hit * targets + target, hit, target, _damage);
                    records.Add(record);
                    if (_duplicates) records.Add(record);
                }
            }
            Playback.Start(records, targets, interval, _emphasisEvery);
            SetPaused(false);
            DrawFrame();
        }

        private void ReleasePresenters()
        {
            _summary?.Dispose();
            _summary = null;
            _presenter?.Dispose();
            _presenter = null;
            Playback = null;
        }

        public void ClearPreview()
        {
            ReleasePresenters();
            _error = null;
            _paused = false;
            DrawFrame();
        }

        public void SetPaused(bool paused)
        {
            _paused = paused;
            _lastUpdate = EditorApplication.timeSinceStartup;
        }

        private void Update()
        {
            if (_paused || Playback == null || (!Playback.Running && !Playback.ShowingSummary)) return;
            double now = EditorApplication.timeSinceStartup;
            Playback.Advance(now - _lastUpdate, _speed);
            _lastUpdate = now;
            DrawFrame();
            Repaint();
        }

        private void DrawFrame()
        {
            Canvas.ForceUpdateCanvases();
            _camera.Render();
        }
    }
}
