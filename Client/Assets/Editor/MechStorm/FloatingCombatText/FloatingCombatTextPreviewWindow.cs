using Feedback = MechStorm.DamageText.Editor.FloatingCombatTextPlayback.Feedback;
using MechStorm.Presentation.CombatGlyph;
using MechStorm.Presentation.Config;
using System;
using System.Collections.Generic;
using MechStorm.Presentation.FloatingCombatText;
using MechStorm.Presentation.DamageSummary;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Record = MechStorm.DamageText.Editor.FloatingCombatTextPlayback.Record;
using EmphasisMode = MechStorm.DamageText.Editor.FloatingCombatTextPlayback.EmphasisMode;

namespace MechStorm.DamageText.Editor
{
    /// <summary>试色与轨迹使用内存副本，只有显式应用时才写入正式配色。</summary>
    public sealed class FloatingCombatTextPreviewWindow : EditorWindow
    {
        private const string StylePath = "Assets/AssetRaw/Configs/" + FloatingCombatTextStyles.Address + ".asset";
        private static readonly int[] Bursts = { 100, 150, 350, 500, 1000 };
        /// <summary>预览列表不包含正式战斗的默认路径，索引不能直接转换为轨迹枚举。</summary>
        private static readonly FloatingCombatTextPath[] Presets = { FloatingCombatTextPath.Vertical, FloatingCombatTextPath.Fan,
            FloatingCombatTextPath.Radial, FloatingCombatTextPath.Ballistic, FloatingCombatTextPath.Stages };
        private static readonly string[] PathNames = { "垂直上浮", "扇形扩散", "全向四散", "抛物线弹射", "溅射停顿上浮" };
        private static readonly string[] MotionNames = { "定向移动", "扩散移动", "停留", "弹道移动" };
        private static readonly string[] SpeedNames = { "0.25×", "0.5×", "1×", "2×", "3×" };
        private static readonly float[] Speeds = { 0.25f, 0.5f, 1, 2, 3 };
        private static readonly string[] EmphasisNames = { "关闭", "全部强调", "固定间隔", "随机概率" };
        /// <summary>模拟项与 Feedback 同序，最后一项用于循环生成全套样例。</summary>
        private static readonly string[] SampleNames = { "伤害", "治疗", "未命中 · MISS", "闪避", "免疫", "无效", "暴击", "弱点", "负数", "百分比", "混合" };
        private const int Mixed = (int)Feedback.Percent + 1;
        private int _sample, _healing = 850, _negative = 120, _percent = 25;
        private EmphasisMode _emphasis;
        private int _gap = 1, _probability = 20;
        private int _damage = 1500, _targets = 9, _hits = 14, _speedIndex = 2;
        private int _preset;
        private readonly HashSet<FloatingCombatTextMotionStage> _collapsed = new();
        private float _interval = 0.08f;
        private bool _duplicates, _paused;
        private double _lastUpdate;
        private enum Panel { Appearance, Animation, Simulation, Glyphs }
        private static readonly string[] Tabs = { "外观", "动画", "模拟", "字形" };
        private static readonly string[] ProofSamples = { "+850", "+25%", "暴击1500", "弱点850" };
        private static readonly string[] AlignNames = { "左对齐", "居中", "右对齐" };
        private CombatGlyphStyle _proof;
        private CombatGlyphCache _proofCache;
        private CombatGlyphLayout _proofLayout;
        private CombatGlyphLayout.Run _proofRun;
        private Sprite[] _proofSprites;
        private string[] _metricNames;
        private int _metricIndex;
        private float _proofSize = 84, _proofSpacing;
        private string _proofText = ProofSamples[0], _proofError;
        private GlyphAlignment _alignment = GlyphAlignment.Center;
        private bool _showGuides = true;
        private readonly Vector2[] _scroll = new Vector2[Tabs.Length];
        private Panel _panel;
        private float _panelWidth = 335, _dragOffset;
        private const float Divider = 6;
        private bool _debug;
        private readonly HashSet<string> _expandedMotions = new() { nameof(FloatingCombatTextStyles.Normal) };
        private Scene _scene;
        private Camera _camera;
        private FloatingCombatTextStyles _shared, _asset, _styles;
        private SerializedObject _fields;
        private FloatingCombatTextSystem _floatingCombatText;
        private DamageSummaryOverlay _damageSummaryOverlay;
        private string _error;
        public FloatingCombatTextPlayback Playback { get; private set; }
        public RenderTexture Preview { get; private set; }

        [MenuItem("MechStorm/Battle/Floating Feedback/Floating Combat Text Preview")]
        private static void Open() => GetWindow<FloatingCombatTextPreviewWindow>("战斗飘字预览").Show();

        private void OnEnable()
        {
            minSize = new Vector2(780, 440);
            _scene = EditorSceneManager.NewPreviewScene();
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
            _shared = _asset = AssetDatabase.LoadAssetAtPath<FloatingCombatTextStyles>(StylePath);
            ResetStyles();
        }

        private void ResetStyles()
        {
            ClearPreview();
            _fields?.Dispose();
            _fields = null;
            if (_styles) DestroyImmediate(_styles);
            _styles = null;
            if (!_asset) return;
            _styles = Instantiate(_asset);
            _styles.hideFlags = HideFlags.HideAndDontSave;
            _collapsed.Clear();
            var path = _styles.Trajectory;
            _preset = Array.IndexOf(Presets, path.Path);
            if (path.Path == FloatingCombatTextPath.Original) ApplyPreset(FloatingCombatTextPath.Vertical);
            else if (_preset < 0) throw new InvalidOperationException($"未知的飘字轨迹：{path.Path}。");
            else if (path.Path == FloatingCombatTextPath.Stages)
            {
                if (path.Stages.Count == 0) throw new InvalidOperationException($"{_asset.name} 使用分段轨迹但未配置阶段。");
                _styles.Trajectory.Rebuild();
                CollapseLaterStages();
            }
            _fields = new SerializedObject(_styles);
        }

        private void OnDisable()
        {
            ReleaseDisplays();
            _fields?.Dispose();
            _fields = null;
            if (_styles) DestroyImmediate(_styles);
            if (_proof) DestroyImmediate(_proof);
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
            if (Preview) DestroyImmediate(Preview);
        }

        /// <summary>预设只是编辑起点，组合运动本身不依赖预设编号。</summary>
        public void ApplyPreset(FloatingCombatTextPath preset)
        {
            int index = Array.IndexOf(Presets, preset);
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(preset));
            if (!_asset || !_styles) throw new InvalidOperationException("应用预设前必须选择飘字配置来源。");
            _preset = index;
            _collapsed.Clear();
            var path = _styles.Trajectory;
            path.Path = FloatingCombatTextPath.Stages;
            path.Stages.Clear();
            if (preset == FloatingCombatTextPath.Stages)
            {
                path.Stages.Add(new FloatingCombatTextMotionStage { Name = "溅射", Motion = FloatingCombatTextMotion.Spread, Seconds = 0.12f,
                    Angle = 360, MinDistance = 35, MaxDistance = 65, Travel = new AnimationCurve(new Keyframe(0, 0, 0, 2), new Keyframe(1, 1)) });
                path.Stages.Add(new FloatingCombatTextMotionStage { Name = "停留", Motion = FloatingCombatTextMotion.Hold, Seconds = 0.28f });
                path.Stages.Add(new FloatingCombatTextMotionStage { Travel = new AnimationCurve(new Keyframe(0, 0), new Keyframe(1, 1, 2, 0)) });
            }
            else
            {
                var motion = preset == FloatingCombatTextPath.Vertical ? FloatingCombatTextMotion.Directional :
                    preset == FloatingCombatTextPath.Ballistic ? FloatingCombatTextMotion.Ballistic : FloatingCombatTextMotion.Spread;
                path.Stages.Add(new FloatingCombatTextMotionStage { Name = PathNames[_preset], Motion = motion, Seconds = 0.7f,
                    Angle = preset == FloatingCombatTextPath.Radial ? 360 : 120, MinDistance = 70, MaxDistance = 115 });
            }
            CollapseLaterStages();
            foreach (var field in FloatingCombatTextPlayback.StyleFields)
                SetCurves(field.Get(_styles), field.Get(_asset));
            RefreshTrajectory();
        }

        private void CollapseLaterStages()
        {
            var stages = _styles.Trajectory.Stages;
            for (int i = 1; i < stages.Count; i++) _collapsed.Add(stages[i]);
        }

        /// <summary>每个样式拥有独立曲线，不修改来源资产。</summary>
        private void SetCurves(FloatingCombatTextStyle style, FloatingCombatTextStyle source)
        {
            if (_styles.Trajectory.Path == FloatingCombatTextPath.Original || Presets[_preset] != FloatingCombatTextPath.Stages)
            {
                style.Scale = new AnimationCurve(source.Scale.keys);
                style.Opacity = new AnimationCurve(source.Opacity.keys);
                return;
            }
            style.Scale = new AnimationCurve(new Keyframe(0, 0.65f), new Keyframe(5f / 65, 1.3f), new Keyframe(12f / 65, 1),
                new Keyframe(40f / 65, 1), new Keyframe(50f / 65, 0.95f), new Keyframe(1, 0.8f));
            style.Opacity = new AnimationCurve(new Keyframe(0, 1), new Keyframe(40f / 65, 1), new Keyframe(50f / 65, 0.9f), new Keyframe(1, 0));
        }

        /// <summary>结构操作在绘制完列表后生效，避免本次布局漏掉后续控件。</summary>
        private void DrawTrajectory()
        {
            EditorGUILayout.LabelField("飘字轨迹 · 实时预览", EditorStyles.boldLabel);
            var path = _styles.Trajectory;
            bool individual = path.Path == FloatingCombatTextPath.Original;
            if (EditorGUILayout.Toggle("按单条样式", individual) != individual)
            {
                if (individual) ApplyPreset(Presets[_preset]);
                else
                {
                    path.Path = FloatingCombatTextPath.Original;
                    foreach (var field in FloatingCombatTextPlayback.StyleFields)
                        SetCurves(field.Get(_styles), field.Get(_asset));
                    RefreshTrajectory();
                }
            }
            if (path.Path == FloatingCombatTextPath.Original) return;
            using (new EditorGUILayout.HorizontalScope())
            {
                int selected = EditorGUILayout.Popup("样式预设", _preset, PathNames);
                if (GUILayout.Button("还原", GUILayout.Width(44)) || selected != _preset) ApplyPreset(Presets[selected]);
            }
            if (path.Path != FloatingCombatTextPath.Stages) return;
            EditorGUILayout.LabelField($"单条总时长  {path.Duration:0.###} 秒 · 0° 向上");
            var stages = path.Stages;
            int from = -1, to = -1;
            EditorGUI.BeginChangeCheck();
            for (int i = 0; i < stages.Count; i++)
            {
                var stage = stages[i];
                using var box = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
                using (new EditorGUILayout.HorizontalScope())
                {
                    bool open = EditorGUILayout.Foldout(!_collapsed.Contains(stage), $"{i + 1}. {stage.Name}  {stage.Seconds:0.##}s", true);
                    if (open) _collapsed.Remove(stage); else _collapsed.Add(stage);
                    using (new EditorGUI.DisabledScope(i == 0))
                        if (GUILayout.Button("↑", GUILayout.Width(25))) { from = i; to = i - 1; }
                    using (new EditorGUI.DisabledScope(i == stages.Count - 1))
                        if (GUILayout.Button("↓", GUILayout.Width(25))) { from = i; to = i + 1; }
                    using (new EditorGUI.DisabledScope(stages.Count == 1))
                        if (GUILayout.Button("删", GUILayout.Width(28))) from = i;
                }
                if (_collapsed.Contains(stage)) continue;
                stage.Name = EditorGUILayout.TextField("名称", stage.Name);
                stage.Motion = (FloatingCombatTextMotion)EditorGUILayout.Popup("运动类型", (int)stage.Motion, MotionNames);
                stage.Seconds = Mathf.Max(0.01f, EditorGUILayout.FloatField("持续秒数", stage.Seconds));
                if (stage.Motion == FloatingCombatTextMotion.Hold) continue;
                stage.Direction = EditorGUILayout.Slider("方向", stage.Direction, -180, 180);
                if (stage.Motion != FloatingCombatTextMotion.Directional)
                    stage.Angle = EditorGUILayout.Slider("扩散角度", stage.Angle, 0, 360);
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.PrefixLabel("距离范围");
                    stage.MinDistance = Mathf.Max(0, EditorGUILayout.FloatField(stage.MinDistance, GUILayout.MinWidth(32)));
                    GUILayout.Label("至", GUILayout.Width(16));
                    stage.MaxDistance = Mathf.Max(stage.MinDistance, EditorGUILayout.FloatField(stage.MaxDistance, GUILayout.MinWidth(32)));
                }
                if (stage.Motion == FloatingCombatTextMotion.Ballistic)
                    stage.Gravity = Mathf.Max(0, EditorGUILayout.FloatField("重力（单位/秒²）", stage.Gravity));
                stage.Travel = EditorGUILayout.CurveField("位移曲线", stage.Travel);
            }
            bool changed = EditorGUI.EndChangeCheck();
            if (from >= 0)
            {
                var stage = stages[from];
                stages.RemoveAt(from);
                if (to >= 0) stages.Insert(to, stage); else _collapsed.Remove(stage);
                GUI.FocusControl(null);
                changed = true;
            }
            if (GUILayout.Button("+ 添加阶段")) { stages.Add(new FloatingCombatTextMotionStage()); changed = true; }
            if (changed) RefreshTrajectory();
        }

        /// <summary>寿命可能变长，已回收的数字也要能在当前时刻重新出现。</summary>
        public void RefreshTrajectory()
        {
            _styles.Trajectory.Rebuild();
            if (Playback == null) return;
            Playback.Seek(Playback.Time, Speeds[_speedIndex]);
            DrawFrame();
            Repaint();
        }

        /// <summary>拖动后保持暂停，可从选中时刻继续。</summary>
        public void Scrub(double seconds)
        {
            SetPaused(true);
            Playback.Seek(seconds, Speeds[_speedIndex]);
            DrawFrame();
            Repaint();
        }

        /// <summary>只提交各类型和汇总的颜色，不能把预览预设的轨迹、曲线或时长写回正式配置。</summary>
        private void ApplyColors(FloatingCombatTextStyles target)
        {
            foreach (var field in FloatingCombatTextPlayback.StyleFields)
                field.Get(target).Tint = field.Get(_styles).Tint;
            target.HitsTint = _styles.HitsTint;
            target.TotalTint = _styles.TotalTint;
            target.CaptionTint = _styles.CaptionTint;
        }

        private void OnProjectChange()
        {
            _shared = AssetDatabase.LoadAssetAtPath<FloatingCombatTextStyles>(StylePath);
            if (!_asset && _styles) ResetStyles();
        }

        private void RefreshColors()
        {
            _floatingCombatText?.Tick(0);
            _damageSummaryOverlay?.Tick(0);
            DrawFrame();
            Repaint();
        }

        /// <summary>配置来源与正式写入目标独立，临时轨迹不能随颜色保存。</summary>
        private void DrawConfigToolbar()
        {
            using var bar = new GUILayout.AreaScope(new Rect(0, 0, position.width, 22));
            using var row = new EditorGUILayout.HorizontalScope(EditorStyles.toolbar);
            GUILayout.Label("配置来源", GUILayout.Width(58));
            EditorGUI.BeginChangeCheck();
            _asset = (FloatingCombatTextStyles)EditorGUILayout.ObjectField(_asset, typeof(FloatingCombatTextStyles), false, GUILayout.MinWidth(100), GUILayout.MaxWidth(310));
            bool changed = EditorGUI.EndChangeCheck();
            if (GUILayout.Button("重置副本", EditorStyles.toolbarButton) || changed) ResetStyles();
            GUILayout.FlexibleSpace();
            GUILayout.Label("仅保存颜色", EditorStyles.miniLabel, GUILayout.Width(75));
            var shared = _shared;
            if (shared && GUILayout.Button("读取正式配置", EditorStyles.toolbarButton))
            {
                _asset = shared;
                ResetStyles();
            }
            using var disabled = new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || !shared || !_asset || !_styles);
            if (!GUILayout.Button("应用颜色", EditorStyles.toolbarButton)) return;
            Undo.RecordObject(shared, "应用战斗飘字颜色");
            ApplyColors(shared);
            EditorUtility.SetDirty(shared);
            AssetDatabase.SaveAssetIfDirty(shared);
            EditorGUIUtility.PingObject(shared);
        }

        private void OnGUI()
        {
            DrawConfigToolbar();
            if (!_asset || !_styles)
            {
                string message = !_shared ? "未找到正式飘字配置：" + StylePath : "请选择飘字配置来源或读取正式配置。";
                EditorGUI.HelpBox(new Rect(5, 26, position.width - 10, 42), message, MessageType.Error);
                return;
            }
            float width = Mathf.Clamp(_panelWidth, 295, Mathf.Max(295, position.width - 405 - Divider));
            DrawDivider(new Rect(width, 22, Divider, position.height - 22));
            var selected = (Panel)GUI.Toolbar(new Rect(5, 26, width - 10, 23), (int)_panel, Tabs);
            if (_panel != selected)
            {
                GUI.FocusControl(null);
                _panel = selected;
                if (_panel == Panel.Glyphs)
                {
                    SetPaused(true);
                    if (!_proof) ResetGlyphProof();
                }
            }
            using (new GUILayout.AreaScope(new Rect(3, 54, width - 6, position.height - 57)))
            using (var scroll = new EditorGUILayout.ScrollViewScope(_scroll[(int)_panel]))
            {
                _scroll[(int)_panel] = scroll.scrollPosition;
                float labels = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = 108;
                switch (_panel)
                {
                    case Panel.Appearance: DrawAppearance(); break;
                    case Panel.Animation: DrawAnimation(); break;
                    case Panel.Simulation: DrawSimulation(); break;
                    case Panel.Glyphs: DrawProofSettings(); break;
                }
                EditorGUIUtility.labelWidth = labels;
            }
            float x = width + Divider;
            using var main = new GUILayout.AreaScope(new Rect(x, 22, position.width - x, position.height - 22));
            if (_panel == Panel.Glyphs)
            {
                DrawProof(GUILayoutUtility.GetRect(1, 1, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true)));
                return;
            }
            DrawPreviewToolbar();
            if (!_shared) EditorGUILayout.HelpBox("未找到正式配置，不能应用颜色：" + StylePath, MessageType.Error);
            if (_error != null) EditorGUILayout.HelpBox(_error, MessageType.Error);
            var rect = GUILayoutUtility.GetRect(1, 1, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(rect, new Color(0.08f, 0.08f, 0.08f));
                GUI.DrawTexture(rect, Preview, ScaleMode.ScaleToFit, false);
            }
            DrawPlaybackControls();
            DrawStatistics();
        }

        /// <summary>捕获拖动直至松开鼠标，避免拖出分隔条后误操作相邻控件。</summary>
        private void DrawDivider(Rect rect)
        {
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.ResizeHorizontal);
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown when e.button == 0 && rect.Contains(e.mousePosition):
                    GUIUtility.hotControl = id;
                    _dragOffset = e.mousePosition.x - rect.x;
                    e.Use();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == id:
                    _panelWidth = Mathf.Clamp(e.mousePosition.x - _dragOffset, 295, Mathf.Max(295, position.width - 405 - Divider));
                    e.Use();
                    Repaint();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == id:
                    GUIUtility.hotControl = 0;
                    e.Use();
                    break;
                case EventType.Repaint:
                    EditorGUI.DrawRect(rect, GUIUtility.hotControl == id ? new Color(0.25f, 0.55f, 0.85f) : new Color(0, 0, 0, 0.22f));
                    break;
            }
        }

        /// <summary>在内存副本上调整度量，不改变正在播放的字形缓存或正式资产。</summary>
        private void ResetGlyphProof()
        {
            if (_proof) DestroyImmediate(_proof);
            _proof = null;
            _proofLayout = null;
            _proofCache = null;
            _proofError = LoadGlyphs(out var source);
            if (_proofError != null) return;
            _proof = Instantiate(source);
            _proof.hideFlags = HideFlags.HideAndDontSave;
            _proofSprites = _proof.GetSprites();
            _metricNames = new string[_proof.Extras.Length + 1];
            _metricNames[0] = "等宽数字 0～9";
            for (int i = 0; i < _proof.Extras.Length; i++) _metricNames[i + 1] = _proof.Extras[i].Text;
            _metricIndex = 0;
            RebuildProof();
        }

        /// <summary>只在换词或更改制作像素时重建，字号、对齐和字距直接作用于已有排版。</summary>
        private void RebuildProof()
        {
            _proofCache = _proof.CreateCache();
            _proofLayout = new CombatGlyphLayout(_proofCache);
            _proofRun = _proofLayout.Add(_proofText, _proof.ReadGlyph);
        }

        private void DrawProofSettings()
        {
            if (GUILayout.Button("重新读取字形配置并重置")) ResetGlyphProof();
            if (!_proof)
            {
                EditorGUILayout.HelpBox(_proofError, MessageType.Error);
                return;
            }
            EditorGUILayout.HelpBox("只调节字形副本，不写回资产，不改变模拟播放。偏移和步进修正以制作像素计，正 Y 向上。", MessageType.Info);
            _proofSize = EditorGUILayout.Slider("预览字号", _proofSize, 12, 144);
            _proofSpacing = EditorGUILayout.Slider("字距", _proofSpacing, -5, 20);
            _alignment = (GlyphAlignment)GUILayout.Toolbar((int)_alignment, AlignNames);
            _showGuides = EditorGUILayout.Toggle("显示辅助线", _showGuides);
            EditorGUI.BeginChangeCheck();
            using (new EditorGUILayout.HorizontalScope())
                foreach (string sample in ProofSamples)
                    if (GUILayout.Button(sample)) { _proofText = sample; GUI.changed = true; }
            _metricIndex = EditorGUILayout.Popup("调节字形", _metricIndex, _metricNames);
            if (GUILayout.Button("查看所选字形"))
            {
                _proofText = _metricIndex == 0 ? "0123456789" : _proof.Extras[_metricIndex - 1].Text;
                GUI.changed = true;
            }
            _proof.CenterAboveBaseline = EditorGUILayout.Slider("中心高于基线", _proof.CenterAboveBaseline, -_proof.SourceSize, _proof.SourceSize);
            var metrics = _metricIndex == 0 ? _proof.DigitMetrics : _proof.Extras[_metricIndex - 1].Metrics;
            float width = _metricIndex == 0 ? _proof.Digits[0].rect.width : _proof.Extras[_metricIndex - 1].Sprite.rect.width;
            metrics.AdvanceDelta = EditorGUILayout.Slider("步进修正", metrics.AdvanceDelta, 1 - width, width);
            metrics.Offset = EditorGUILayout.Vector2Field("绘制偏移", metrics.Offset);
            if (EditorGUI.EndChangeCheck())
            {
                if (_metricIndex == 0) _proof.DigitMetrics = metrics;
                else _proof.Extras[_metricIndex - 1].Metrics = metrics;
                RebuildProof();
            }
            EditorGUILayout.LabelField($"{_proofText}  ·  {_proofRun.Count} 字形  ·  宽 {_proofRun.Measure(_proofSize, _proofSpacing):0.##}");
            EditorGUILayout.HelpBox("蓝色：共同基线和锚点。黄色：各字形逻辑步进。绿色：原画布边界。超出视区时请调小字号。", MessageType.None);
        }

        /// <summary>使用实际排版、裁边顶点和图集 UV；IMGUI 的 Y 轴与排版方向相反。</summary>
        private void DrawProof(Rect area)
        {
            if (Event.current.type != EventType.Repaint || _proofLayout == null) return;
            GUI.BeginGroup(area);
            EditorGUI.DrawRect(new Rect(0, 0, area.width, area.height), new Color(0.045f, 0.07f, 0.11f));
            float baseline = area.height / 2;
            float anchor = _alignment == GlyphAlignment.Center ? area.width / 2 : _alignment == GlyphAlignment.Left ? 20 : area.width - 20;
            float left = CombatGlyphLayout.Left(_proofRun, anchor, _proofSize, _proofSpacing, _alignment);
            if (_showGuides)
            {
                EditorGUI.DrawRect(new Rect(0, baseline, area.width, 1), Color.cyan);
                EditorGUI.DrawRect(new Rect(anchor, 0, 1, area.height), Color.cyan);
            }
            for (int i = 0; i < _proofRun.Count; i++)
            {
                float x = left + _proofLayout.Position(_proofRun, i, _proofSize, _proofSpacing, out int index);
                var quad = _proofCache.GetQuad(index);
                var image = new Rect(x + quad.xMin * _proofSize, baseline - quad.yMax * _proofSize, quad.width * _proofSize, quad.height * _proofSize);
                GUI.DrawTextureWithTexCoords(image, _proofCache.AtlasTexture, _proofCache.GetUV(index));
                if (!_showGuides) continue;
                var sprite = _proofSprites[index];
                float scale = _proofSize / _proof.SourceSize;
                var origin = new Vector2(image.xMin, image.yMax) - Vector2.Scale(sprite.textureRectOffset, new Vector2(scale, -scale));
                var canvas = new Rect(origin.x, origin.y - sprite.rect.height * scale, sprite.rect.width * scale, sprite.rect.height * scale);
                EditorGUI.DrawRect(new Rect(canvas.x, canvas.y, canvas.width, 1), Color.green);
                EditorGUI.DrawRect(new Rect(canvas.x, canvas.yMax, canvas.width, 1), Color.green);
                EditorGUI.DrawRect(new Rect(canvas.x, canvas.y, 1, canvas.height), Color.green);
                EditorGUI.DrawRect(new Rect(canvas.xMax, canvas.y, 1, canvas.height), Color.green);
                float step = _proofCache.GetAdvance(index) * _proofSize;
                float y = baseline + _proofSize * 0.65f;
                EditorGUI.DrawRect(new Rect(x - step / 2, y, step, 1), Color.yellow);
                EditorGUI.DrawRect(new Rect(x - step / 2, y - 4, 1, 9), Color.yellow);
                EditorGUI.DrawRect(new Rect(x + step / 2, y - 4, 1, 9), Color.yellow);
            }
            GUI.EndGroup();
        }

        private void DrawAppearance()
        {
            EditorGUILayout.LabelField("局部飘字 · 位图字形", EditorStyles.boldLabel);
            _fields.Update();
            EditorGUILayout.PropertyField(_fields.FindProperty("FontSize"), new GUIContent("字号（需重播）"));
            if (_fields.ApplyModifiedPropertiesWithoutUndo()) ClearPreview();
            foreach (var field in FloatingCombatTextPlayback.StyleFields) DrawStyle(field.Field, field.Title);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("右侧汇总", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(_fields.FindProperty("HitsTint"), new GUIContent("连击次数"));
                EditorGUILayout.PropertyField(_fields.FindProperty("TotalTint"), new GUIContent("总伤害"));
                EditorGUILayout.PropertyField(_fields.FindProperty("CaptionTint"), new GUIContent("中文标签"));
            }
            if (_fields.ApplyModifiedPropertiesWithoutUndo()) RefreshColors();
        }

        private void DrawStyle(string field, string title)
        {
            using var box = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            var style = _fields.FindProperty(field);
            EditorGUILayout.PropertyField(style.FindPropertyRelative("Tint"), new GUIContent("颜色"));
            EditorGUILayout.PropertyField(style.FindPropertyRelative("Size"), new GUIContent("大小倍率"));
            EditorGUILayout.PropertyField(style.FindPropertyRelative("CharacterSpacing"), new GUIContent("字间距"));
        }

        private void DrawAnimation()
        {
            DrawTrajectory();
            _fields.Update();
            foreach (var field in FloatingCombatTextPlayback.StyleFields)
            {
                bool open = _expandedMotions.Contains(field.Field);
                DrawMotion(field.Field, field.Title + "动画", ref open);
                if (open) _expandedMotions.Add(field.Field);
                else _expandedMotions.Remove(field.Field);
            }
            if (_fields.ApplyModifiedPropertiesWithoutUndo()) RefreshTrajectory();
        }

        private void DrawMotion(string field, string title, ref bool expanded)
        {
            using var box = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            expanded = EditorGUILayout.Foldout(expanded, title, true);
            if (!expanded) return;
            var style = _fields.FindProperty(field);
            if (_styles.Trajectory.Path == FloatingCombatTextPath.Original)
            {
                EditorGUILayout.PropertyField(style.FindPropertyRelative("Duration"), new GUIContent("持续秒数"));
                EditorGUILayout.PropertyField(style.FindPropertyRelative("HorizontalSpread"), new GUIContent("水平分散"));
                EditorGUILayout.PropertyField(style.FindPropertyRelative("Rise"), new GUIContent("上浮距离"));
                EditorGUILayout.PropertyField(style.FindPropertyRelative("Travel"), new GUIContent("位移曲线"));
            }
            EditorGUILayout.PropertyField(style.FindPropertyRelative("SpawnOffset"), new GUIContent("出生偏移"));
            EditorGUILayout.PropertyField(style.FindPropertyRelative("Scale"), new GUIContent("缩放曲线"));
            EditorGUILayout.PropertyField(style.FindPropertyRelative("Opacity"), new GUIContent("透明度曲线"));
        }

        private void DrawSimulation()
        {
            EditorGUILayout.LabelField("战斗飘字输入", EditorStyles.boldLabel);
            _sample = EditorGUILayout.Popup("模拟内容", _sample, SampleNames);
            if (_sample == (int)Feedback.Damage || _sample == Mixed)
                _damage = Mathf.Max(0, EditorGUILayout.IntField("每条实际伤害", _damage));
            if (_sample == (int)Feedback.Healing || _sample == Mixed)
                _healing = Mathf.Max(1, EditorGUILayout.IntField("每条治疗量", _healing));
            if (_sample == (int)Feedback.Negative || _sample == Mixed)
                _negative = Mathf.Max(1, EditorGUILayout.IntField("负数绝对值", _negative));
            if (_sample == (int)Feedback.Percent || _sample == Mixed)
                _percent = Mathf.Max(0, EditorGUILayout.IntField("百分比（%）", _percent));
            if (_sample == Mixed)
                EditorGUILayout.HelpBox("十种输入依次循环，仅实际伤害计入右侧汇总。免疫、无效、暴击和弱点分别使用独立样式。", MessageType.Info);
            _targets = EditorGUILayout.IntSlider("目标数", _targets, 1, 25);
            _hits = EditorGUILayout.IntSlider("播放段数", _hits, 1, 40);
            _interval = EditorGUILayout.Slider("段间隔（秒）", _interval, 0, 1);
            if (_sample == (int)Feedback.Damage || _sample == Mixed)
            {
                _emphasis = (EmphasisMode)EditorGUILayout.Popup("强调模式", (int)_emphasis, EmphasisNames);
                if (_emphasis == EmphasisMode.FixedGap)
                {
                    _gap = EditorGUILayout.IntSlider("强调间隔", _gap, 0, 10);
                    EditorGUILayout.LabelField(_gap == 0 ? "0 表示关闭强调" : $"每 {_gap} 条普通后显示 1 条强调（跨目标）", EditorStyles.miniLabel);
                }
                else if (_emphasis == EmphasisMode.Probability)
                    _probability = EditorGUILayout.IntSlider("强调概率（%）", _probability, 0, 100);
            }
            EditorGUILayout.LabelField("模拟输入在下次播放时生效", EditorStyles.miniLabel);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("压力测试 · 同帧发射", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
                foreach (int count in Bursts)
                    if (GUILayout.Button(count.ToString())) Play(25, count / 25, 0);
            EditorGUILayout.Space();
            _debug = EditorGUILayout.Foldout(_debug, "调试选项", true);
            if (!_debug) return;
            _duplicates = EditorGUILayout.Toggle("重复投递记录", _duplicates);
            EditorGUILayout.LabelField($"去重 {Playback?.Duplicates ?? 0}    丢失 {Playback?.Lost ?? 0}");
        }

        private void DrawPreviewToolbar()
        {
            using var row = new EditorGUILayout.HorizontalScope(EditorStyles.toolbar);
            if (GUILayout.Button("单次播放", EditorStyles.toolbarButton)) Play(1, 1, 0);
            if (GUILayout.Button("单体多段", EditorStyles.toolbarButton)) Play(1, _hits, _interval);
            if (GUILayout.Button("范围播放", EditorStyles.toolbarButton)) PlayRange();
            if (GUILayout.Button("混合对照", EditorStyles.toolbarButton)) PlayMixed();
            GUILayout.FlexibleSpace();
            GUILayout.Label(_styles.Trajectory.Path == FloatingCombatTextPath.Original ? "按单条样式" : PathNames[_preset], EditorStyles.miniLabel);
        }

        private void DrawPlaybackControls()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                using (new EditorGUI.DisabledScope(Playback == null || !(Playback.Running || Playback.ShowingSummary)))
                    if (GUILayout.Button(_paused ? "继续" : "暂停", EditorStyles.toolbarButton)) SetPaused(!_paused);
                if (GUILayout.Button("清空", EditorStyles.toolbarButton)) ClearPreview();
                GUILayout.FlexibleSpace();
                GUILayout.Label("播放速度", EditorStyles.miniLabel);
                _speedIndex = EditorGUILayout.Popup(_speedIndex, SpeedNames, EditorStyles.toolbarPopup, GUILayout.Width(68));
            }
            using var timeline = new EditorGUILayout.HorizontalScope();
            using var disabled = new EditorGUI.DisabledScope(Playback == null);
            float end = (float)(Playback?.LocalEnd ?? 0);
            float time = Mathf.Min(end, (float)(Playback?.Time ?? 0));
            EditorGUI.BeginChangeCheck();
            float selected = GUILayout.HorizontalSlider(time, 0, Playback == null ? 1 : end);
            if (EditorGUI.EndChangeCheck()) Scrub(selected);
            GUILayout.Label($"{time:0.000} / {end:0.000} s", GUILayout.Width(122));
        }

        private void DrawStatistics()
        {
            var p = Playback;
            using var bar = new EditorGUILayout.HorizontalScope(EditorStyles.toolbar);
            GUILayout.Label($"活动 {p?.Active ?? 0}   生成 {p?.Generated ?? 0}   峰值 {p?.Peak ?? 0}   回收 {p?.Retired ?? 0}", EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"连击 {p?.Combo ?? 0}   总伤害 {p?.Total ?? 0}", EditorStyles.miniLabel);
        }

        /// <summary>同帧每种输入一个独立目标，便于直接对比数字、符号和中英文字形。</summary>
        public void PlayMixed()
        {
            _sample = Mixed;
            Play(Mixed, 1, 0);
        }

        public void PlayRange() => Play(_targets, _hits, _interval);

        /// <summary>读取已绑定的源 Sprite，避免 GetSprite 克隆和依赖图集内的排列顺序。</summary>
        private static string LoadGlyphs(out CombatGlyphStyle style)
        {
            style = AssetDatabase.LoadAssetAtPath<CombatGlyphStyle>(CombatGlyphStyle.AssetPath);
            if (!style) return "未找到战斗字形配置：" + CombatGlyphStyle.AssetPath;
            if (!style.Atlas) return "战斗字形配置缺少图集：" + style.name;
            foreach (var sprite in style.GetSprites())
            {
                if (!sprite.packed || !style.Atlas.CanBindTo(sprite))
                    return $"{sprite.name} 未绑定图集。请启用 Sprite Atlas V2 - Enabled 并检查图集收录。";
            }
            return null;
        }

        private void Play(int targets, int hits, double interval)
        {
            if (!_asset || !_styles) throw new InvalidOperationException("缺少飘字样式来源，请选择配置或检查 " + StylePath);
            _error = null;
            if (_floatingCombatText == null)
            {
                _error = LoadGlyphs(out var glyphStyle);
                if (_error != null) return;
                var glyphs = glyphStyle.CreateCache();
                var captions = AssetDatabase.LoadAssetAtPath<Font>("Assets/AssetRaw/Fonts/SourceHanSansSC-Regular.otf");
                if (!captions)
                {
                    _error = "战斗汇总缺少思源黑体。";
                    return;
                }
                _floatingCombatText = new FloatingCombatTextSystem(_camera, glyphs, Preview.width, _styles.FontSize, glyphStyle.ReadGlyph, _styles);
                _damageSummaryOverlay = new DamageSummaryOverlay(_camera, glyphs, captions, Preview.width, _styles);
                Playback = new FloatingCombatTextPlayback(_floatingCombatText, _styles, _damageSummaryOverlay);
            }
            var records = new List<Record>(targets * hits);
            for (int hit = 0; hit < hits; hit++)
            {
                for (int target = 0; target < targets; target++)
                {
                    int id = hit * targets + target;
                    var kind = (Feedback)(_sample == Mixed ? id % Mixed : _sample);
                    int value = kind switch
                    {
                        Feedback.Damage => _damage,
                        Feedback.Healing => _healing,
                        Feedback.Negative => _negative,
                        Feedback.Percent => _percent,
                        _ => 0
                    };
                    var record = new Record(id, hit, target, value, kind);
                    records.Add(record);
                    if (_duplicates) records.Add(record);
                }
            }
            Playback.Start(records, targets, interval, _emphasis, _gap, _probability);
            SetPaused(false);
            DrawFrame();
        }

        private void ReleaseDisplays()
        {
            _damageSummaryOverlay?.Dispose();
            _damageSummaryOverlay = null;
            _floatingCombatText?.Dispose();
            _floatingCombatText = null;
            Playback = null;
        }

        public void ClearPreview()
        {
            ReleaseDisplays();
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
            Playback.Advance(now - _lastUpdate, Speeds[_speedIndex]);
            _lastUpdate = now;
            DrawFrame();
            Repaint();
        }

        private void DrawFrame()
        {
            _camera.Render();
        }
    }
}
