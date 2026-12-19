using MechStorm.Presentation.CombatGlyph;
using MechStorm.Presentation.Config;
using System.Collections;
using System.Collections.Generic;
using MechStorm.DamageText.Editor;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Record = MechStorm.DamageText.Editor.FloatingCombatTextPlayback.Record;
using EmphasisMode = MechStorm.DamageText.Editor.FloatingCombatTextPlayback.EmphasisMode;

namespace MechStorm.Presentation.Tests
{
    public sealed class DamageTextPreviewTests
    {
        private FloatingCombatTextPreviewWindow _window;
        private int _scenes;
        private const System.Reflection.BindingFlags Flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        private Camera PreviewCamera => (Camera)typeof(FloatingCombatTextPreviewWindow).GetField("_camera", Flags).GetValue(_window);
        private Mesh OwnedMesh() => DamageTextRenderingTests.OwnedMesh(typeof(FloatingCombatTextPreviewWindow).GetField("_floatingCombatText", Flags).GetValue(_window));

        [SetUp]
        public void Open()
        {
            _scenes = EditorSceneManager.previewSceneCount;
            _window = ScriptableObject.CreateInstance<FloatingCombatTextPreviewWindow>();
            _window.ShowUtility();
            _window.PlayRange();
            _window.SetPaused(true);
            Assert.NotNull(_window.Playback, typeof(FloatingCombatTextPreviewWindow).GetField("_error",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(_window) as string);
        }

        [TearDown]
        public void Close()
        {
            var texture = _window.Preview;
            _window.Close();
            Assert.IsFalse(texture);
            Assert.AreEqual(_scenes, EditorSceneManager.previewSceneCount);
        }

        /// <summary>提示词、负数和百分比均不构成攻击，倒拖时也不应重复累计。</summary>
        [Test]
        public void MixedGlyphPreviewOnlyCountsActualDamage()
        {
            _window.PlayMixed();
            _window.SetPaused(true);
            foreach (double time in new[] { 0.2, 0.0 })
            {
                _window.Scrub(time);
                Assert.AreEqual(10, _window.Playback.Active);
                Assert.AreEqual(1, _window.Playback.Combo);
                Assert.AreEqual(1500L, _window.Playback.Total);
                // 1500、+850、六个整词、-120、+25% 共 22 个四边形。
                Assert.AreEqual(22 * 4, OwnedMesh().vertexCount);
            }
        }

        /// <summary>同一帧的提示按各自时长回收，不能继承未命中或强调伤害的颜色。</summary>
        [Test]
        public void IndependentWordStylesDriveColorAndLifetime()
        {
            var styles = (FloatingCombatTextStyles)typeof(FloatingCombatTextPreviewWindow).GetField("_styles", Flags).GetValue(_window);
            styles.Trajectory.Path = FloatingCombatTextPath.Original;
            var words = new[] { styles.Immune, styles.Invalid, styles.Critical, styles.Weakness };
            var colors = new[] { Color.cyan, Color.gray, Color.red, Color.yellow };
            var records = new Record[words.Length];
            for (int i = 0; i < words.Length; i++)
            {
                words[i].Tint = colors[i];
                words[i].Duration = (i + 1) * 0.25f;
                records[i] = new Record(i, 0, i, 0, (FloatingCombatTextPlayback.Feedback)((int)FloatingCombatTextPlayback.Feedback.Immune + i));
            }
            _window.Playback.Start(records, records.Length, 0);
            var actual = OwnedMesh().colors32;
            for (int i = 0; i < words.Length; i++) Assert.AreEqual((Color32)colors[i], actual[i * 4]);
            _window.Scrub(0.6);
            Assert.AreEqual(2, _window.Playback.Active);
            Assert.Zero(_window.Playback.Combo);
            Assert.Zero(_window.Playback.Total);
            _window.Scrub(0);
            Assert.AreEqual(4, _window.Playback.Active);
        }

        [Test]
        public void MissingStyleSourceStopsPlaybackWithoutCreatingDefaults()
        {
            var type = typeof(FloatingCombatTextPreviewWindow);
            type.GetField("_asset", Flags).SetValue(_window, null);
            type.GetMethod("ResetStyles", Flags).Invoke(_window, null);
            Assert.IsNull(type.GetField("_styles", Flags).GetValue(_window));
            Assert.IsNull(_window.Playback);
            Assert.Throws<System.InvalidOperationException>(() => _window.PlayRange());
        }

        /// <summary>实际窗口展示辅助线时不改变原有回放或污染正式字形。</summary>
        [UnityTest]
        public IEnumerator GlyphProofUsesIsolatedMetricsAndKeepsPlayback()
        {
            var type = typeof(FloatingCombatTextPreviewWindow);
            var panel = type.GetField("_panel", Flags);
            panel.SetValue(_window, System.Enum.Parse(panel.FieldType, "Glyphs"));
            type.GetMethod("ResetGlyphProof", Flags).Invoke(_window, null);
            var copy = (CombatGlyphStyle)type.GetField("_proof", Flags).GetValue(_window);
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<CombatGlyphStyle>(CombatGlyphStyle.AssetPath);
            Assert.AreNotSame(asset, copy);
            var playback = _window.Playback;
            int combo = playback.Combo;
            float before = asset.DigitMetrics.AdvanceDelta;
            copy.DigitMetrics.AdvanceDelta += 10;
            foreach (string sample in new[] { "+850", "+25%", "暴击1500" })
            {
                type.GetField("_proofText", Flags).SetValue(_window, sample);
                type.GetMethod("RebuildProof", Flags).Invoke(_window, null);
                var run = (CombatGlyphLayout.Run)type.GetField("_proofRun", Flags).GetValue(_window);
                Assert.AreEqual(sample == "暴击1500" ? 5 : 4, run.Count);
                _window.Repaint();
                yield return null;
            }
            Assert.AreEqual(before, asset.DigitMetrics.AdvanceDelta);
            Assert.AreSame(playback, _window.Playback);
            Assert.AreEqual(combo, playback.Combo);
        }

        [UnityTest]
        public IEnumerator WindowDrawsPausesResumesAndClears()
        {
            yield return null;
            yield return null;
            var playback = _window.Playback;
            Assert.AreEqual(9, playback.Generated);
            Assert.AreEqual(13500, playback.Total);
            Assert.IsTrue(HasBrightPixels());
            Assert.IsTrue(HasBrightPixels(740, 960), "预览右侧应显示汇总");
            _window.SetPaused(false);
            double deadline = UnityEditor.EditorApplication.timeSinceStartup + 8;
            while ((playback.Running || playback.ShowingSummary) && UnityEditor.EditorApplication.timeSinceStartup < deadline) yield return null;
            Assert.IsFalse(playback.Running);
            Assert.IsFalse(playback.ShowingSummary);
            Assert.AreEqual(126, playback.Generated);
            Assert.AreEqual(189000, playback.Total);
            Assert.AreEqual(126, playback.Retired);
            Assert.IsFalse(HasBrightPixels());
            _window.PlayRange();
            _window.ClearPreview();
            Assert.IsNull(_window.Playback);
            Assert.IsFalse(HasBrightPixels());
        }

        /// <summary>从模拟页使用的播放入口核对网格，不从统计计数推算颜色。</summary>
        [UnityTest]
        public IEnumerator EmphasisModesRespectNormalGapsAndDuplicates()
        {
            var type = typeof(FloatingCombatTextPreviewWindow);
            void Set(string name, object value) => type.GetField(name, Flags).SetValue(_window, value);
            var styles = (FloatingCombatTextStyles)type.GetField("_styles", Flags).GetValue(_window);
            styles.Normal.Tint = Color.white;
            styles.Emphasis.Tint = Color.red;
            Set("_damage", 8);
            Set("_targets", 3);
            Set("_hits", 2);
            Set("_interval", 0f);
            Set("_duplicates", true);
            Set("_panel", System.Enum.Parse(type.GetField("_panel", Flags).FieldType, "Simulation"));
            void Check(string expected)
            {
                _window.PlayRange();
                _window.SetPaused(true);
                var colors = OwnedMesh().colors32;
                Assert.AreEqual(24, colors.Length);
                for (int i = 0; i < expected.Length; i++)
                    Assert.AreEqual((Color32)(expected[i] == 'R' ? Color.red : Color.white), colors[i * 4], $"记录 {i + 1}");
                Assert.AreEqual(6, _window.Playback.Duplicates);
                Assert.AreEqual(6, _window.Playback.Combo);
                Assert.AreEqual(48, _window.Playback.Total);
                _window.Repaint();
            }
            Check("WWWWWW");
            Set("_emphasis", EmphasisMode.All);
            Check("RRRRRR");
            Set("_emphasis", EmphasisMode.FixedGap);
            Check("WRWRWR");
            yield return null;
            Set("_gap", 2);
            Check("WWRWWR");
            Set("_gap", 0);
            Check("WWWWWW");
            Set("_emphasis", EmphasisMode.Probability);
            Set("_probability", 0);
            Check("WWWWWW");
            yield return null;
            Set("_probability", 100);
            Check("RRRRRR");
        }

        [Test]
        public void ProbabilityKeepsColorsAcrossSeeksAndTrajectoryRefresh()
        {
            var records = new Record[100];
            for (int i = 0; i < records.Length; i++) records[i] = new Record(i, i / 25, i % 25, 8);
            var p = _window.Playback;
            var state = Random.state;
            p.Start(records, 25, 0.08, EmphasisMode.Probability, probability: 50);
            p.Advance(0.26);
            var colors = OwnedMesh().colors32;
            Assert.AreEqual(400, colors.Length);
            Assert.AreEqual(state, Random.state);
            _window.Scrub(0.05);
            Assert.AreEqual(25, p.Active);
            _window.Scrub(0.26);
            CollectionAssert.AreEqual(colors, OwnedMesh().colors32);
            _window.RefreshTrajectory();
            CollectionAssert.AreEqual(colors, OwnedMesh().colors32);
            Assert.AreEqual(800, p.Total);
        }

        /// <summary>真实窗口接收鼠标事件，切换面板和调整宽度不能消费暂停时间。</summary>
        [UnityTest]
        public IEnumerator TabsAndDividerPreservePausedPlayback()
        {
            var type = typeof(FloatingCombatTextPreviewWindow);
            var styles = (FloatingCombatTextStyles)type.GetField("_styles", Flags).GetValue(_window);
            _window.position = new Rect(_window.position.position, new Vector2(920, 550));
            _window.ApplyPreset(FloatingCombatTextPath.Stages);
            _window.Scrub(0.26);
            var p = _window.Playback;
            var snapshot = (p.Time, p.Combo, p.Total, p.Active);
            var vertices = OwnedMesh().vertices;
            styles.Normal.Tint = Color.cyan;
            void Send(EventType kind, float x, float y) => _window.SendEvent(new Event { type = kind, button = 0, mousePosition = new Vector2(x, y) });
            yield return null;
            yield return null;
            var tabs = (string[])type.GetField("Tabs", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
            float width = (float)type.GetField("_panelWidth", Flags).GetValue(_window);
            foreach (int tab in new[] { 1, 2, 3, 0 })
            {
                float center = 5 + (tab + 0.5f) * (width - 10) / tabs.Length;
                Send(EventType.MouseDown, center, 36);
                Send(EventType.MouseUp, center, 36);
                _window.Repaint();
                yield return null;
                Assert.AreEqual(tab, System.Convert.ToInt32(type.GetField("_panel", Flags).GetValue(_window)));
            }
            Send(EventType.MouseDown, 338, 140);
            Send(EventType.MouseDrag, 405, 140);
            Send(EventType.MouseUp, 405, 140);
            yield return null;
            Assert.AreEqual(402f, type.GetField("_panelWidth", Flags).GetValue(_window));
            _window.position = new Rect(_window.position.position, _window.minSize);
            _window.Repaint();
            yield return null;
            yield return null;
            Assert.AreSame(p, _window.Playback);
            Assert.AreEqual(snapshot, (p.Time, p.Combo, p.Total, p.Active));
            Assert.AreEqual(Color.cyan, styles.Normal.Tint);
            Assert.AreEqual(3, styles.Trajectory.Stages.Count);
            CollectionAssert.AreEqual(vertices, OwnedMesh().vertices);
            Assert.IsTrue(HasBrightPixels());
        }

        /// <summary>同一批同位数字固定在半程，比对切换前后的实际网格，避免把重播当作实时编辑。</summary>
        [UnityTest]
        public IEnumerator PausedTrajectoryChangesKeepHitsAndReplayDeterministically()
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var styles = (FloatingCombatTextStyles)typeof(FloatingCombatTextPreviewWindow).GetField("_styles", flags).GetValue(_window);
            var renderer = OwnedMesh();
            var path = styles.Trajectory;
            Assert.AreEqual(FloatingCombatTextPath.Stages, path.Path);
            Assert.AreEqual(FloatingCombatTextMotion.Directional, path.Stages[0].Motion);
            var p = _window.Playback;
            var records = new Record[14];
            for (int i = 0; i < records.Length; i++) records[i] = new Record(i, i, 0, 8);
            p.Start(records, 1, 0);
            p.Advance(0.35);
            var initial = renderer.vertices;
            Vector3[] Switch(FloatingCombatTextPath mode)
            {
                _window.ApplyPreset(mode);
                var stage = path.Stages[0];
                stage.MinDistance = stage.MaxDistance = 100;
                stage.Gravity = 400;
                _window.RefreshTrajectory();
                return renderer.vertices;
            }
            var up = Switch(FloatingCombatTextPath.Vertical);
            Assert.AreEqual(56, up.Length);
            Assert.AreEqual(3.75f, up[0].y - initial[0].y, 0.01f);
            for (int i = 4; i < up.Length; i += 4) Assert.AreEqual(up[0], up[i]);
            var center = up[0] - Vector3.up * 50;
            var fan = Switch(FloatingCombatTextPath.Fan);
            for (int i = 0; i < fan.Length; i += 4)
                Assert.LessOrEqual(Vector3.Angle(Vector3.up, fan[i] - center), 60.01f);
            var arc = Switch(FloatingCombatTextPath.Ballistic);
            for (int i = 0; i < arc.Length; i += 4)
                Assert.AreEqual(24.5f, fan[i].y - arc[i].y, 0.01f);
            var radial = Switch(FloatingCombatTextPath.Radial);
            var quadrants = new HashSet<int>();
            for (int i = 0; i < radial.Length; i += 4)
            {
                var v = radial[i] - center;
                Assert.AreEqual(50, v.magnitude, 0.01f);
                quadrants.Add((v.x > 0 ? 1 : 0) + (v.y > 0 ? 2 : 0));
            }
            Assert.AreEqual(4, quadrants.Count);
            yield return null;
            yield return null;
            Assert.IsTrue(HasBrightPixels(380, 580));
            Assert.AreSame(p, _window.Playback);
            Assert.AreEqual(14, p.Active);
            Assert.AreEqual(14, p.Combo);
            Assert.AreEqual(112, p.Total);
            CollectionAssert.AreEqual(radial, renderer.vertices);
            _window.ApplyPreset(FloatingCombatTextPath.Vertical);
            CollectionAssert.AreEqual(initial, renderer.vertices);
            Switch(FloatingCombatTextPath.Radial);
            p.Start(records, 1, 0);
            p.Advance(0.35);
            CollectionAssert.AreEqual(radial, renderer.vertices);
            p.Advance(2);
            Assert.Zero(p.Active);
            Assert.AreEqual(14, p.Retired);
        }

        /// <summary>方向、射程、曲线和重力独立；跨越空档后下一条仍须切换方向。</summary>
        [Test]
        public void TrajectoryControlsAndSeparatedHits()
        {
            var path = new FloatingCombatTextTrajectory { Path = FloatingCombatTextPath.Fan, Direction = 90, Angle = 0,
                MinDistance = 80, MaxDistance = 120, Travel = AnimationCurve.Linear(0, 0, 1, 0.5f) };
            Assert.AreEqual(25, path.Sample(0, 0.5f, 0.35f).x, 0.01f);
            Assert.AreEqual(0, path.Sample(0.8f, 0.5f, 0.35f).y, 0.01f);
            Assert.That(path.Sample(-0.5f, 1, 0.7f).magnitude, Is.InRange(40f, 60f));
            Assert.AreNotEqual(path.Sample(-0.5f, 1, 0.7f), path.Sample(0.5f, 1, 0.7f));
            path.Path = FloatingCombatTextPath.Ballistic;
            path.Direction = 0;
            path.Travel = AnimationCurve.Linear(0, 0, 1, 1);
            float peak = path.Sample(0, 0.4f, 0.28f).y;
            Assert.Greater(peak, 0);
            Assert.Less(path.Sample(0, 0.9f, 0.63f).y, peak);

            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var styles = (FloatingCombatTextStyles)typeof(FloatingCombatTextPreviewWindow).GetField("_styles", flags).GetValue(_window);
            var renderer = OwnedMesh();
            styles.Trajectory.Path = FloatingCombatTextPath.Radial;
            var p = _window.Playback;
            p.Start(new[] { new Record(0, 0, 0, 8), new Record(1, 1, 0, 8) }, 1, 1);
            p.Advance(0.25);
            var first = renderer.bounds.center;
            p.Advance(0.6);
            Assert.Zero(p.Active);
            p.Advance(0.4);
            Assert.Greater(Vector3.Distance(first, renderer.bounds.center), 20);
            Assert.AreEqual(2, p.Combo);
        }

        /// <summary>从向下溅射的落点垂直离场，停留期间不能继续漂移。</summary>
        [UnityTest]
        public IEnumerator SplashHoldsThenRisesFromEachLandingPoint()
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var styles = (FloatingCombatTextStyles)typeof(FloatingCombatTextPreviewWindow).GetField("_styles", flags).GetValue(_window);
            var renderer = OwnedMesh();
            var p = _window.Playback;
            _window.ApplyPreset(FloatingCombatTextPath.Stages);
            var path = styles.Trajectory;
            Assert.AreEqual(0.65f, path.Duration, 0.0001f);
            Assert.AreEqual(1.3f, styles.Normal.Scale.Evaluate(5f / 65), 0.001f);
            Assert.AreEqual(1, styles.Emphasis.Opacity.Evaluate(0.5f));
            var down = path.Sample(-1, 0, 0.12f);
            Assert.That(down.y, Is.InRange(-65f, -35f));
            Assert.Less(path.Sample(-1, 0, 0.06f).y, down.y * 0.5f);
            Assert.AreEqual(down, path.Sample(-1, 0, 0.39f));
            Assert.Less(Vector2.Distance(down, path.Sample(-1, 0, 0.40001f)), 0.01f);
            Assert.AreEqual(down.y + 75, path.Sample(-1, 1, path.Duration).y, 0.001f);
            var records = new Record[14];
            for (int i = 0; i < records.Length; i++) records[i] = new Record(i, 0, 0, 8);
            p.Start(records, 1, 0, EmphasisMode.FixedGap, gap: 2);
            _window.Scrub(0.15);
            var landed = renderer.vertices;
            Assert.AreEqual(56, landed.Length);
            _window.Scrub(0.38);
            yield return null;
            yield return null;
            CollectionAssert.AreEqual(landed, renderer.vertices);
            Assert.IsTrue(HasBrightPixels(360, 600));
            _window.Scrub(0.6);
            var rising = renderer.vertices;
            for (int i = 0; i < landed.Length; i += 4)
            {
                var delta = (rising[i] + rising[i + 2] - landed[i] - landed[i + 2]) / 2;
                Assert.AreEqual(0, delta.x, 1.5f);
                Assert.AreEqual(48, delta.y, 1.5f);
            }
            _window.Scrub(0.7);
            Assert.Zero(p.Active);
            path.Stages[1].Seconds = 0.7f;
            _window.RefreshTrajectory();
            Assert.AreEqual(14, p.Active);
            Assert.AreEqual(1.07f, path.Duration, 0.0001f);
            Assert.AreEqual(down, path.Sample(-1, 0, 0.7f));
            // 延长停留后 0.7 秒已超过整条寿命的 40/65，缩放开始独立收缩。
            var resized = renderer.vertices;
            float widthRatio = (resized[2].x - resized[0].x) / (landed[2].x - landed[0].x);
            Assert.That(widthRatio, Is.InRange(0.95f, 0.9999f));
            // 固定缩放后再逐顶点精确验证全部数字都从原落点恢复。
            styles.Normal.Scale = AnimationCurve.Constant(0, 1, 1);
            styles.Emphasis.Scale = AnimationCurve.Constant(0, 1, 1);
            _window.RefreshTrajectory();
            CollectionAssert.AreEqual(landed, renderer.vertices);
            Assert.AreEqual(14, p.Combo);
            Assert.AreEqual(112, p.Total);
            _window.ApplyPreset(FloatingCombatTextPath.Vertical);
            _window.Scrub(0.25);
            Assert.AreEqual(14, p.Active);
            Assert.AreEqual(1, path.Stages.Count);
            Assert.AreEqual(FloatingCombatTextMotion.Directional, path.Stages[0].Motion);
        }

        /// <summary>回退和重新跨过多次命中后，统计只包含当前时刻前的唯一记录。</summary>
        [Test]
        public void ScrubbingOverlappingHitsRespectsSlowMotionAndDuplicates()
        {
            _window.ApplyPreset(FloatingCombatTextPath.Stages);
            var p = _window.Playback;
            var records = new List<Record>();
            for (int i = 0; i < 14; i++)
            {
                records.Add(new Record(i, i, 0, 10));
                records.Add(new Record(i, i, 0, 10));
            }
            p.Start(records, 1, 0.08, EmphasisMode.FixedGap, gap: 1);
            Assert.AreEqual(1.69, p.LocalEnd, 0.0001);
            p.Advance(2, 0.25);
            Assert.AreEqual(0.5, p.Time);
            Assert.AreEqual(7, p.Active);
            p.Advance(1, 0.5);
            Assert.AreEqual(13, p.Generated);
            Assert.AreEqual(8, p.Active);
            _window.Scrub(0.08);
            Assert.AreEqual(2, p.Active);
            Assert.AreEqual(2, p.Duplicates);
            Assert.AreEqual(20, p.Total);
            _window.Scrub(1.05);
            Assert.AreEqual(14, p.Combo);
            Assert.AreEqual(14, p.Duplicates);
            Assert.AreEqual(140, p.Total);
            Assert.AreEqual(9, p.Peak);
            p.Advance(3);
            Assert.AreEqual(14, p.Retired);
            Assert.IsFalse(p.ShowingSummary);
            _window.Scrub(0);
            Assert.AreEqual(1, p.Active);
            Assert.AreEqual(1, p.Combo);
        }

        /// <summary>自定义弹道使用段内时间，增删和重排后按新的接缝采样。</summary>
        [Test]
        public void EditableStagesUseLocalTimeAndActualPreviousEndpoint()
        {
            var path = new FloatingCombatTextTrajectory { Path = FloatingCombatTextPath.Stages };
            var hold = new FloatingCombatTextMotionStage { Motion = FloatingCombatTextMotion.Hold, Seconds = 0.5f };
            var arc = new FloatingCombatTextMotionStage { Motion = FloatingCombatTextMotion.Ballistic, Direction = 90, Angle = 0,
                Seconds = 0.5f, MinDistance = 100, MaxDistance = 100, Gravity = 160, Travel = AnimationCurve.Linear(0, 0.25f, 1, 0.75f) };
            path.Stages.Add(hold);
            path.Stages.Add(arc);
            path.Stages.Add(new FloatingCombatTextMotionStage());
            path.Rebuild();
            Assert.AreEqual(Vector2.zero, path.Sample(0, 0, 0.5f));
            Assert.Less(Vector2.Distance(new Vector2(50, -20), path.Sample(0, 0, 1)), 0.001f);
            Assert.Less(Vector2.Distance(new Vector2(50, 55), path.Sample(0, 1, 1.25f)), 0.001f);
            path.Stages.Remove(hold);
            path.Stages.Reverse();
            path.Rebuild();
            Assert.AreEqual(0.75f, path.Duration);
            Assert.AreEqual(Vector2.up * 75, path.Sample(0, 0, 0.25f));
        }

        [Test]
        public void PresetMenuResetsToVertical()
        {
            var type = typeof(FloatingCombatTextPreviewWindow);
            const System.Reflection.BindingFlags shared = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
            const System.Reflection.BindingFlags instance = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var presets = (FloatingCombatTextPath[])type.GetField("Presets", shared).GetValue(null);
            var names = (string[])type.GetField("PathNames", shared).GetValue(null);
            CollectionAssert.AreEqual(new[] { "垂直上浮", "扇形扩散", "全向四散", "抛物线弹射", "溅射停顿上浮" }, names);
            CollectionAssert.AreEqual(new[] { FloatingCombatTextPath.Vertical, FloatingCombatTextPath.Fan, FloatingCombatTextPath.Radial,
                FloatingCombatTextPath.Ballistic, FloatingCombatTextPath.Stages }, presets);
            for (int i = 0; i < presets.Length; i++)
            {
                _window.ApplyPreset(presets[i]);
                Assert.AreEqual(i, type.GetField("_preset", instance).GetValue(_window));
            }
            type.GetMethod("ResetStyles", instance).Invoke(_window, null);
            Assert.AreEqual(0, type.GetField("_preset", instance).GetValue(_window));
            var path = ((FloatingCombatTextStyles)type.GetField("_styles", instance).GetValue(_window)).Trajectory;
            Assert.AreEqual(FloatingCombatTextPath.Stages, path.Path);
            Assert.AreEqual(1, path.Stages.Count);
            Assert.AreEqual(FloatingCombatTextMotion.Directional, path.Stages[0].Motion);
            Assert.Zero(path.Stages[0].Direction);
        }

        [Test]
        public void PaletteRefreshesPausedFrameAndCopiesOnlyColors()
        {
            var type = typeof(FloatingCombatTextPreviewWindow);
            var target = ScriptableObject.CreateInstance<FloatingCombatTextStyles>();
            try
            {
                Assert.AreEqual(new Color32(255, 69, 65, 255), (Color32)target.Emphasis.Tint);
                target.Normal.Duration = 2;
                type.GetField("_asset", Flags).SetValue(_window, target);
                type.GetMethod("ResetStyles", Flags).Invoke(_window, null);
                _window.PlayRange();
                var styles = (FloatingCombatTextStyles)type.GetField("_styles", Flags).GetValue(_window);
                var summary = type.GetField("_damageSummaryOverlay", Flags).GetValue(_window);
                var captions = (Mesh)summary.GetType().GetField("_captions", Flags).GetValue(summary);
                _window.Playback.Start(new[] { new Record(1, 0, 0, 1), new Record(2, 0, 1, 2) }, 2, 0, EmphasisMode.FixedGap, gap: 1);
                _window.Scrub(0.25);
                styles.Normal.Duration = 3;
                styles.Normal.Tint = Color.cyan;
                styles.Emphasis.Tint = Color.green;
                styles.Immune.Tint = Color.blue;
                styles.Invalid.Tint = Color.gray;
                styles.Critical.Tint = Color.yellow;
                styles.Weakness.Tint = Color.magenta;
                styles.HitsTint = Color.magenta;
                styles.TotalTint = new Color32(15, 66, 123, 160);
                styles.CaptionTint = Color.blue;
                type.GetMethod("RefreshColors", Flags).Invoke(_window, null);
                Assert.AreEqual(0.25, _window.Playback.Time);
                Assert.AreEqual(3, _window.Playback.Total);
                Assert.AreEqual((Color32)Color.cyan, OwnedMesh().colors32[0]);
                Assert.AreEqual((Color32)Color.green, OwnedMesh().colors32[4]);
                var mesh = DamageTextRenderingTests.OwnedMesh(summary);
                Assert.AreEqual((Color32)Color.magenta, mesh.colors32[0]);
                Assert.AreEqual(new Color32(15, 66, 123, 160), mesh.colors32[4]);
                Assert.AreEqual((Color32)Color.blue, captions.colors32[0]);
                Assert.AreEqual((Color32)Color.blue, captions.colors32[19]);
                _window.Playback.Advance(1.075);
                Assert.AreEqual(80, mesh.colors32[4].a);
                Assert.AreEqual(Color.white, target.Normal.Tint);
                type.GetMethod("ApplyColors", Flags).Invoke(_window, new object[] { target });
                Assert.AreEqual(styles.Normal.Tint, target.Normal.Tint);
                Assert.AreEqual(styles.Emphasis.Tint, target.Emphasis.Tint);
                Assert.AreEqual(styles.Immune.Tint, target.Immune.Tint);
                Assert.AreEqual(styles.Invalid.Tint, target.Invalid.Tint);
                Assert.AreEqual(styles.Critical.Tint, target.Critical.Tint);
                Assert.AreEqual(styles.Weakness.Tint, target.Weakness.Tint);
                Assert.AreEqual(styles.HitsTint, target.HitsTint);
                Assert.AreEqual(styles.TotalTint, target.TotalTint);
                Assert.AreEqual(styles.CaptionTint, target.CaptionTint);
                Assert.AreEqual(2, target.Normal.Duration);
                Assert.AreEqual(FloatingCombatTextPath.Original, target.Trajectory.Path);
            }
            finally
            {
                Object.DestroyImmediate(target);
            }
        }

        /// <summary>以打包纹理实际像素矩形核对十个字形，不依赖 Sprite 原始网格的顶点数量。</summary>
        [Test]
        public void PackedDigitsUseOneMeshAndRespectTrimSpacingAndTint()
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var styles = (FloatingCombatTextStyles)typeof(FloatingCombatTextPreviewWindow).GetField("_styles", flags).GetValue(_window);
            var glyphStyle = UnityEditor.AssetDatabase.LoadAssetAtPath<CombatGlyphStyle>(CombatGlyphStyle.AssetPath);
            Assert.AreEqual(1, PreviewCamera.scene.rootCount);
            var renderer = OwnedMesh();
            var owned = OwnedMesh();
            styles.Normal.Tint = Color.white;
            styles.Emphasis.Tint = new Color32(255, 69, 65, 255);
            styles.Normal.CharacterSpacing = 3;
            var records = new[] { new Record(0, 0, 0, 1234567890) };
            _window.Playback.Start(records, 1, 0);
            _window.Scrub(0.35);
            var mesh = renderer;
            Assert.AreEqual(40, mesh.vertexCount);
            Assert.AreEqual(60, mesh.triangles.Length);
            Assert.IsEmpty(mesh.uv2);
            var uv = mesh.uv;
            var vertices = mesh.vertices;
            float unit = styles.FontSize / glyphStyle.SourceSize;
            Texture shared = null;
            for (int i = 0; i < 10; i++)
            {
                int digit = (i + 1) % 10;
                var sprite = glyphStyle.Digits[digit];
                if (i == 0) shared = sprite.texture;
                Assert.AreEqual(shared, sprite.texture);
                Assert.IsTrue(sprite.packed);
                var rect = sprite.textureRect;
                int v = i * 4;
                Assert.AreEqual(rect.xMin, uv[v].x * shared.width, 0.001f);
                Assert.AreEqual(rect.yMin, uv[v].y * shared.height, 0.001f);
                Assert.AreEqual(rect.xMax, uv[v + 2].x * shared.width, 0.001f);
                Assert.AreEqual(rect.yMax, uv[v + 2].y * shared.height, 0.001f);
                float origin = vertices[v].x - sprite.textureRectOffset.x * unit;
                float width = sprite.rect.width * unit;
                Assert.AreEqual((i - 4.5f) * (width + 3) - width * 0.5f, origin, 0.001f);
                Assert.AreEqual(rect.width * unit, vertices[v + 2].x - vertices[v].x, 0.001f);
            }
            Assert.AreEqual(new Color32(255, 255, 255, 255), mesh.colors32[0]);
            Assert.IsTrue(HasBrightPixels(360, 600, false));
            _window.Playback.Start(records, 1, 0, EmphasisMode.All);
            _window.Scrub(0.35);
            Assert.AreSame(owned, OwnedMesh());
            Assert.AreEqual(new Color32(255, 69, 65, 255), renderer.colors32[0]);
            Assert.IsTrue(HasBrightPixels(350, 610, true));
            _window.Scrub(0.63);
            Assert.That((int)renderer.colors32[0].a, Is.InRange(1, 254));
        }

        private bool HasBrightPixels(int left = 0, int right = 960, bool? red = null)
        {
            var previous = RenderTexture.active;
            var pixels = new Texture2D(960, 540, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = _window.Preview;
                pixels.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                var colors = pixels.GetPixels32();
                for (int i = 0; i < colors.Length; i++)
                {
                    var c = colors[i];
                    if (i % 960 < left || i % 960 >= right || c.r <= 160) continue;
                    if (red == null || (red.Value ? c.g < 130 && c.b < 130 : c.g > 160 && c.b > 160)) return true;
                }
                return false;
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(pixels);
            }
        }

        [Test]
        public void SummaryDoesNotLeakAcrossActionsOrAccelerateFinalHold()
        {
            var p = _window.Playback;
            p.Start(new[] { new Record(0, 0, 0, 0) }, 1, 0);
            Assert.AreEqual(1, p.Generated);
            Assert.IsFalse(p.ShowingSummary);
            var hits = new[] { 32, 28, 35, 31, 29, 34 };
            var sums = new[] { 32, 60, 95, 126, 155, 189 };
            var records = new List<Record>();
            for (int i = 0; i < hits.Length; i++) records.Add(new Record(i, i + 1, 0, hits[i]));
            p.Start(records, 1, 0.75);
            Assert.AreEqual(0, p.Total);
            Assert.IsFalse(p.ShowingSummary);
            for (int i = 0; i < hits.Length; i++)
            {
                p.Advance(0.25, 3);
                Assert.AreEqual(sums[i], p.Total);
                Assert.AreEqual(i + 1, p.Combo);
                Assert.IsTrue(p.ShowingSummary);
            }
            p.Advance(1.19, 3);
            Assert.AreEqual(0, p.Active);
            Assert.IsTrue(p.ShowingSummary);
            p.Advance(0.27, 3);
            Assert.IsFalse(p.ShowingSummary);
            Assert.AreEqual(189, p.Total);
            p.Start(new[] { new Record(0, 0, 0, 150), new Record(1, 0, 1, 120), new Record(2, 0, 2, 180) }, 3, 0);
            Assert.AreEqual(450, p.Total);
            Assert.AreEqual(3, p.Combo);
            p.Clear();
            Assert.IsFalse(p.ShowingSummary);
        }

        [Test]
        public void SameTargetDistinctRecordsAndEarlyExit()
        {
            var p = _window.Playback;
            var records = new[] { new Record(1, 0, 0, 32), new Record(1, 0, 0, 32), new Record(2, 0, 0, 32),
                new Record(3, 0, 1, 0), new Record(4, 1, 1, 28), new Record(1, 2, 0, 32) };
            p.Start(records, 2, 0.5, EmphasisMode.FixedGap, gap: 1);
            Assert.AreEqual(3, p.Generated);
            Assert.AreEqual(2, p.Combo);
            Assert.AreEqual(64, p.Total);
            p.Advance(1.1);
            Assert.AreEqual(1, p.Active);
            Assert.AreEqual(3, p.Retired);
            Assert.AreEqual(2, p.Duplicates);
            Assert.AreEqual(3, p.Combo);
            Assert.AreEqual(92, p.Total);
            p.Clear();
            p.Advance(3);
            Assert.AreEqual(0, p.Total);
            Assert.AreEqual(0, p.Generated);
            p.Start(records, 2, 0);
            Assert.AreEqual(4, p.Active);
            Assert.AreEqual(92, p.Total);
        }

        [Test]
        public void ReplaysAllSpeedAndBurstPresets()
        {
            var styles = (FloatingCombatTextStyles)typeof(FloatingCombatTextPreviewWindow).GetField("_styles",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(_window);
            styles.Trajectory.Path = FloatingCombatTextPath.Radial;
            var p = _window.Playback;
            foreach (int targets in new[] { 1, 5, 9, 25 })
            {
                var records = new List<Record>();
                for (int hit = 0; hit < 14; hit++)
                    for (int target = 0; target < targets; target++)
                        records.Add(new Record(records.Count, hit, target, 10));
                foreach (int speed in new[] { 1, 2, 3 })
                {
                    p.Start(records, targets, 0.08, EmphasisMode.FixedGap, gap: 2);
                    for (int i = 0; i < 40; i++) p.Advance(0.05, speed);
                    Assert.AreEqual(records.Count, p.Generated);
                    Assert.Zero(p.Duplicates);
                    Assert.AreEqual(targets * 14, p.Combo);
                    Assert.AreEqual(targets * 140, p.Total);
                    Assert.AreEqual(targets * 9, p.Peak);
                    Assert.AreEqual(targets * 14, p.Retired);
                    Assert.AreEqual(0, p.Lost);
                    Assert.IsFalse(p.Running);
                }
            }
            foreach (int count in new[] { 100, 150, 350, 500, 1000 })
            {
                var records = new List<Record>();
                for (int i = 0; i < count; i++) records.Add(new Record(i, 0, i % 25, int.MaxValue));
                p.Start(records, 25, 0, EmphasisMode.FixedGap, gap: 2);
                Assert.AreEqual(count, p.Active);
                Assert.AreEqual(count, p.Peak);
                Assert.AreEqual((long)count * int.MaxValue, p.Total);
                p.Advance(2);
                Assert.AreEqual(count, p.Retired);
            }
        }

        /// <summary>测量同一预览实例的生成和动画更新，不把输入准备、像素读回或断言算入帧耗时。</summary>
        [TestCase(FloatingCombatTextPath.Vertical)]
        [TestCase(FloatingCombatTextPath.Stages)]
        public void MeasurePlaybackAndRecycling(FloatingCombatTextPath preset)
        {
            _window.ApplyPreset(preset);
            var p = _window.Playback;
            var renderer = OwnedMesh();
            var nodes = PreviewCamera.scene.rootCount;
            var timer = new System.Diagnostics.Stopwatch();
            var frames = new double[31];
            Debug.Log($"DamageRun {SystemInfo.processorType} {SystemInfo.graphicsDeviceName} {_window.Preview.width}x{_window.Preview.height}");
            foreach (int count in new[] { 1, 14, 70, 100, 126, 150, 350, 500, 1000 })
            {
                int targets = count % 14 == 0 ? count / 14 : Mathf.Min(25, count);
                var records = new Record[count];
                for (int i = 0; i < count; i++) records[i] = new Record(i, i / targets, i % targets, 1500);
                foreach (double interval in count % 14 == 0 ? new[] { 0.08, 0.0 } : new[] { 0.0 })
                {
                    double first = 0;
                    long firstBytes = 0;
                    for (int pass = 0; pass < 2; pass++)
                    {
                        long before = System.GC.GetAllocatedBytesForCurrentThread();
                        timer.Restart();
                        p.Start(records, targets, interval, EmphasisMode.FixedGap, gap: 2);
                        timer.Stop();
                        long startBytes = System.GC.GetAllocatedBytesForCurrentThread() - before;
                        if (pass == 0)
                        {
                            first = timer.Elapsed.TotalMilliseconds;
                            firstBytes = startBytes;
                        }
                        // 间隔发射在首批开始回收前进入峰值，连续采样覆盖后续命中与回收。
                        if (interval > 0) p.Advance(0.64);
                        int peak = interval == 0 ? count : targets * 9;
                        Assert.AreEqual(peak, p.Active);
                        Assert.AreEqual(peak * 16, renderer.vertexCount);
                        before = System.GC.GetAllocatedBytesForCurrentThread();
                        for (int i = 0; i < frames.Length; i++)
                        {
                            timer.Restart();
                            p.Advance(1.0 / 60);
                            timer.Stop();
                            frames[i] = timer.Elapsed.TotalMilliseconds;
                        }
                        long bytes = System.GC.GetAllocatedBytesForCurrentThread() - before;
                        System.Array.Sort(frames);
                        p.Advance(3);
                        Assert.AreEqual(count, p.Generated);
                        Assert.AreEqual(peak, p.Peak);
                        Assert.AreEqual(count, p.Combo);
                        Assert.AreEqual(1500L * count, p.Total);
                        Assert.AreEqual(count, p.Retired);
                        Assert.Zero(p.Lost);
                        Assert.Zero(p.Duplicates);
                        Assert.Zero(p.Active);
                        Assert.Zero(renderer.vertexCount);
                        Assert.IsFalse(p.Running || p.ShowingSummary);
                        Assert.AreEqual(nodes, PreviewCamera.scene.rootCount);
                        if (pass == 1)
                            Debug.Log($"DamageRun {preset} n={count} gap={interval} peak={peak} start={first:F3}ms/{firstBytes}B median={frames[15]:F3}ms max={frames[30]:F3}ms alloc31={bytes}B nodes={nodes}");
                    }
                }
            }
        }
    }
}
