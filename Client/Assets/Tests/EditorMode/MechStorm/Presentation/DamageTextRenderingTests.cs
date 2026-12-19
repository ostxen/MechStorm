using MechStorm.Presentation.CombatGlyph;
using MechStorm.Presentation.FloatingCombatText;
using MechStorm.Presentation.DamageSummary;
using MechStorm.Presentation.Config;
using System;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MechStorm.Presentation.Tests
{
    /// <summary>让节点和集中网格在同一个离屏相机上提交相同的数字。</summary>
    public sealed class DamageTextRenderingTests
    {
        /// <summary>隔离正式场景的临时渲染环境。</summary>
        private Scene _scene;
        /// <summary>固定每世界单位一个像素。</summary>
        private Camera _camera;
        /// <summary>两种绘制共用的颜色缓冲。</summary>
        private RenderTexture _target;
        /// <summary>使用工程已有的静态字形，不写入图集。</summary>
        private CombatGlyphStyle _glyphStyle;
        private Sprite[] _sprites;
        private CombatGlyphCache _glyphCache;
        private Font _font;
        private FloatingCombatTextStyles _styles;

        /// <summary>先移入预览场景再添加组件，避免在打开的场景中运行组件。</summary>
        private GameObject Create(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, _scene);
            if (parent) go.transform.SetParent(parent, false);
            return go;
        }

        /// <summary>创建固定正交投影和黑色背景。</summary>
        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.NewPreviewScene();
            _glyphStyle = AssetDatabase.LoadAssetAtPath<CombatGlyphStyle>(CombatGlyphStyle.AssetPath);
            _sprites = _glyphStyle.GetSprites();
            _glyphCache = _glyphStyle.CreateCache();
            _font = AssetDatabase.LoadAssetAtPath<Font>("Assets/AssetRaw/Fonts/SourceHanSansSC-Regular.otf");
            _styles = ScriptableObject.CreateInstance<FloatingCombatTextStyles>();
            _camera = Create("Damage camera").AddComponent<Camera>();
            _camera.enabled = false;
            _camera.scene = _scene;
            _camera.transform.position = Vector3.back * 10;
            _camera.orthographic = true;
            _camera.orthographicSize = 270;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.black;
            _target = new RenderTexture(960, 540, 24);
            _camera.targetTexture = _target;
        }

        /// <summary>测试失败也不保留临时场景和渲染纹理。</summary>
        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.ClosePreviewScene(_scene);
            Object.DestroyImmediate(_styles);
            Object.DestroyImmediate(_target);
        }

        /// <summary>只在计时外读回像素，避免 GPU 同步影响采样。</summary>
        /// <summary>从实际源画布独立计算期望值，不依赖字符长度或裁边后的纹理宽度。</summary>
        [Test]
        public void MixedMetricsSeparateAdvanceFromInkAndAlignAtAllAnchors()
        {
            var style = Object.Instantiate(_glyphStyle);
            try
            {
                int plus = Array.FindIndex(style.Extras, g => g.Text == "+");
                var sprite = style.Extras[plus].Sprite;
                float digit = style.Digits[0].rect.width;
                float sign = sprite.rect.width;
                float size = style.SourceSize;
                var original = new CombatGlyphLayout(style.CreateCache());
                var unchanged = original.Add("+850", style.ReadGlyph);
                Assert.AreEqual(sign + digit * 3, unchanged.Measure(size, 0), 0.001f);
                style.DigitMetrics.AdvanceDelta = 3;
                style.Extras[plus].Metrics.AdvanceDelta = -15;
                style.Extras[plus].Metrics.Offset = new Vector2(7, -4);
                style.CenterAboveBaseline = 12;
                var cache = style.CreateCache();
                var layout = new CombatGlyphLayout(cache);
                var mixed = layout.Add("+850", style.ReadGlyph);
                var number = layout.Add("+", style.ReadGlyph, "850");
                float width = sign - 15 + (digit + 3) * 3 + 6;
                Assert.AreEqual(width, mixed.Measure(size, 2), 0.001f);
                Assert.AreEqual(width, number.Measure(size, 2), 0.001f);
                Assert.AreEqual(30, CombatGlyphLayout.Left(mixed, 30, size, 2, GlyphAlignment.Left), 0.001f);
                Assert.AreEqual(30 - width / 2, CombatGlyphLayout.Left(mixed, 30, size, 2, GlyphAlignment.Center), 0.001f);
                Assert.AreEqual(30 - width, CombatGlyphLayout.Left(mixed, 30, size, 2, GlyphAlignment.Right), 0.001f);
                float x = layout.Position(number, 0, size, 2, out int index);
                Assert.AreEqual((sign - 15) / 2, x, 0.001f);
                var quad = cache.GetQuad(index);
                Assert.AreEqual(sprite.textureRectOffset.x - sign / 2 + 7, quad.xMin * size, 0.001f);
                Assert.AreEqual(sprite.textureRectOffset.y - sprite.rect.height / 2 + 8, quad.yMin * size, 0.001f);
                Assert.AreEqual(sign - 15 + 2 + (digit + 3) / 2, layout.Position(number, 1, size, 2, out int eight), 0.001f);
                Assert.AreEqual(8, eight);
                style.Extras[plus].Metrics.AdvanceDelta = -sign;
                Assert.Throws<InvalidOperationException>(() => style.CreateCache());
            }
            finally { Object.DestroyImmediate(style); }
        }

        private Color32[] Pixels()
        {
            var previous = RenderTexture.active;
            var image = new Texture2D(_target.width, _target.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = _target;
                image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
                return image.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(image);
            }
        }

        internal static Mesh OwnedMesh(object damageText)
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var renderer = damageText.GetType().GetField("_renderer", flags).GetValue(damageText);
            return (Mesh)renderer.GetType().GetField("_mesh", flags).GetValue(renderer);
        }

        /// <summary>用 Unity 的原生精灵逐字绘制作为独立像素参照。</summary>
        private void Reference(int value, Vector3 center)
        {
            string text = value.ToString();
            float step = _glyphStyle.Digits[0].rect.width * 24f / _glyphStyle.SourceSize;
            for (int i = 0; i < text.Length; i++)
            {
                var sprite = _sprites[text[i] - '0'];
                var node = Create("Reference");
                node.transform.position = center + Vector3.right * ((i - (text.Length - 1) * 0.5f) * step);
                node.transform.localScale = Vector3.one * (sprite.pixelsPerUnit * 24 / _glyphStyle.SourceSize);
                node.AddComponent<SpriteRenderer>().sprite = sprite;
            }
        }

        private Color32[] ReferenceFrame()
        {
            Render();
            var frame = Pixels();
            foreach (var node in _scene.GetRootGameObjects()) if (node != _camera.gameObject) Object.DestroyImmediate(node);
            return frame;
        }

        /// <summary>组合数字、符号和整词的四角 UV 必须来自指定源图。</summary>
        [Test]
        public void SymbolsAndWholeWordsUseTheDigitMesh()
        {
            using var text = new FloatingCombatTextSystem(_camera, _glyphCache, 960, 32, _glyphStyle.ReadGlyph);
            text.ShowNumber(8, Vector3.zero, _styles.Healing);
            text.ShowNumber(-1, Vector3.zero, _styles.Normal);
            text.ShowText("-25%", Vector3.zero, _styles.Normal);
            foreach (string word in new[] { "MISS", "闪避", "免疫", "无效", "暴击", "弱点" })
                text.ShowText(word, Vector3.zero, _styles.Normal);
            text.Tick(0);

            string[] expected = { "CombatGlyph_Plus", "CombatGlyph_8", "CombatGlyph_Minus", "CombatGlyph_1",
                "CombatGlyph_Minus", "CombatGlyph_2", "CombatGlyph_5", "CombatGlyph_Percent", "CombatGlyph_Miss",
                "CombatGlyph_Dodge", "CombatGlyph_Immune", "CombatGlyph_Invalid", "CombatGlyph_Critical", "CombatGlyph_Weakness" };
            var mesh = OwnedMesh(text);
            Assert.AreEqual(expected.Length * 4, mesh.vertexCount);
            var uv = mesh.uv;
            for (int i = 0; i < expected.Length; i++)
            {
                var sprite = Array.Find(_sprites, s => s.name == expected[i]);
                Assert.NotNull(sprite, expected[i]);
                var rect = sprite.textureRect;
                Assert.AreEqual(rect.xMin, uv[i * 4].x * sprite.texture.width, 0.001f);
                Assert.AreEqual(rect.yMin, uv[i * 4].y * sprite.texture.height, 0.001f);
                Assert.AreEqual(rect.xMax, uv[i * 4 + 2].x * sprite.texture.width, 0.001f);
                Assert.AreEqual(rect.yMax, uv[i * 4 + 2].y * sprite.texture.height, 0.001f);
            }
        }

        /// <summary>已匹配的前缀不能残留在共享排版中，也不能影响其他飘字。</summary>
        [Test]
        public void MissingGlyphFailsAtCreationWithoutKeepingPartialText()
        {
            using var text = new FloatingCombatTextSystem(_camera, _glyphCache, 960, 32, _glyphStyle.ReadGlyph);
            text.ShowText("MISS", Vector3.zero, _styles.Miss);
            var error = Assert.Throws<InvalidOperationException>(() => text.ShowText("暴击说明", Vector3.zero, _styles.Normal));
            StringAssert.Contains("暴击说明", error.Message);
            StringAssert.Contains("索引 2", error.Message);
            Assert.AreEqual(1, text.Count);
            text.ShowText("闪避", Vector3.zero, _styles.Dodge);
            text.Tick(0);
            Assert.AreEqual(8, OwnedMesh(text).vertexCount);
        }

        /// <summary>仅加载数字时，缺失的正负号不能被忽略或另用字体绘制。</summary>
        [TestCase(-8, "-8")]
        [TestCase(8, "+8")]
        public void MissingSignFailsBeforeAddingNumber(int value, string expected)
        {
            var digits = Object.Instantiate(_glyphStyle);
            try
            {
                digits.Extras = Array.Empty<CombatGlyphStyle.Glyph>();
                using var text = new FloatingCombatTextSystem(_camera, digits.CreateCache(), 960, 32, digits.ReadGlyph);
                var error = Assert.Throws<InvalidOperationException>(() => text.ShowNumber(value, Vector3.zero, _styles.Healing, true));
                StringAssert.Contains(expected, error.Message);
                Assert.AreEqual(0, text.Count);
                Assert.IsFalse(text.HasPendingBattleEndText);
            }
            finally
            {
                Object.DestroyImmediate(digits);
            }
        }

        /// <summary>前一条过期时，暂时不可见的混排仍应保留整词、百分号和可调字距。</summary>
        [Test]
        public void MixedLayoutSurvivesExpiryOffscreenAndSpacingChanges()
        {
            using var text = new FloatingCombatTextSystem(_camera, _glyphCache, 960, 32, _glyphStyle.ReadGlyph);
            var style = _styles.Normal;
            style.Scale = AnimationCurve.Constant(0, 1, 1);
            style.Duration = 1;
            _styles.Miss.Duration = 0.1f;
            text.ShowText("MISS", Vector3.zero, _styles.Miss);
            text.ShowText("暴击2%", Vector3.zero, style);
            text.Tick(0);
            var mesh = OwnedMesh(text);
            var original = mesh.uv;
            Assert.AreEqual(16, original.Length);

            _camera.transform.position = Vector3.forward * 10;
            text.Tick(0.2f);
            Assert.AreEqual(0, mesh.vertexCount);
            _camera.transform.position = Vector3.back * 10;
            text.Tick(0);
            Assert.AreEqual(12, mesh.vertexCount);
            CollectionAssert.AreEqual(new ArraySegment<Vector2>(original, 4, 12), mesh.uv);
            var before = mesh.vertices;
            style.CharacterSpacing += 3;
            text.Tick(0);
            var after = mesh.vertices;
            for (int i = 0; i < 3; i++)
                Assert.AreEqual((i - 1) * 3, after[i * 4].x - before[i * 4].x, 0.001f);
        }

        /// <summary>直接在测试网格写入哨兵，区分复用通道和用相同内容重新提交。</summary>
        [Test]
        public void PausedBitmapOnlySubmitsChangedChannels()
        {
            using var text = new FloatingCombatTextSystem(_camera, _glyphCache, 960, 32, _glyphStyle.ReadGlyph);
            var style = _styles.Normal;
            text.ShowText("+25%", Vector3.zero, style);
            text.Tick(0);
            var mesh = OwnedMesh(text);
            var positions = mesh.vertices;
            var colors = mesh.colors32;
            var uv = mesh.uv;
            positions[0] += Vector3.right * 100;
            colors[0] = new Color32(1, 2, 3, 4);
            uv[0] = new Vector2(-1, -1);
            mesh.vertices = positions;
            mesh.colors32 = colors;
            mesh.uv = uv;

            Render();
            text.Tick(0);
            CollectionAssert.AreEqual(positions, mesh.vertices);
            CollectionAssert.AreEqual(colors, mesh.colors32);
            CollectionAssert.AreEqual(uv, mesh.uv);

            style.Tint = Color.red;
            text.Tick(0);
            Assert.AreEqual((Color32)Color.red, mesh.colors32[0]);
            CollectionAssert.AreEqual(positions, mesh.vertices);
            colors[0] = new Color32(5, 6, 7, 8);
            mesh.colors32 = colors;
            _camera.transform.position += Vector3.right * 10;
            text.Tick(0);
            Assert.AreEqual(positions[0].x - 110, mesh.vertices[0].x, 0.001f);
            CollectionAssert.AreEqual(colors, mesh.colors32);
            CollectionAssert.AreEqual(uv, mesh.uv);
        }

        /// <summary>相同顶点数也要识别替换；清空后重用缓存必须完整恢复所有通道。</summary>
        [Test]
        public void SameLengthReplacementAndClearRestoreBitmapChannels()
        {
            using var text = new FloatingCombatTextSystem(_camera, _glyphCache, 960, 32, _glyphStyle.ReadGlyph);
            text.ShowNumber(1, Vector3.zero, 0.1f);
            text.Tick(0);
            var mesh = OwnedMesh(text);
            var first = mesh.uv;
            text.ShowNumber(8, Vector3.zero, 1);
            text.Tick(0.1f);
            Assert.AreEqual(4, mesh.vertexCount);
            var second = mesh.uv;
            Assert.AreNotEqual(first[0], second[0]);
            var vertices = mesh.vertices;
            var colors = mesh.colors32;
            text.Clear();
            Assert.AreEqual(0, mesh.vertexCount);
            text.ShowNumber(8, Vector3.zero, 1);
            text.Tick(0);
            CollectionAssert.AreEqual(second, mesh.uv);
            CollectionAssert.AreEqual(vertices, mesh.vertices);
            CollectionAssert.AreEqual(colors, mesh.colors32);
        }

        [Test]
        public void RuntimeDigitsMatchLabelsAndExpireIndependently()
        {
            using var damageText = new FloatingCombatTextSystem(_camera, _glyphCache, 960, 24, _glyphStyle.ReadGlyph);
            var values = new[] { 0, 1, 150, 9999, 225143, int.MaxValue };
            for (int i = 0; i < values.Length; i++)
            {
                var position = new Vector3(0, 150 - i * 60);
                Reference(values[i], position);
                damageText.ShowNumber(values[i], position, i == 0 ? 0.25f : 1);
            }
            var expected = ReferenceFrame();
            for (int i = 0; i < values.Length; i++) Reference(i == 0 ? 8 : values[i], new Vector3(0, 150 - i * 60));
            var replaced = ReferenceFrame();
            damageText.Tick(0);
            Render();
            AssertSameDigits(expected, Pixels());
            damageText.ShowNumber(8, new Vector3(0, 150), 1.25f);
            damageText.Tick(0.25f);
            Assert.AreEqual(6, damageText.Count);
            Render();
            AssertSameDigits(replaced, Pixels());
            damageText.Tick(0.75f);
            Assert.AreEqual(1, damageText.Count);
            damageText.Tick(0.25f);
            Assert.AreEqual(0, damageText.Count);
            Render();
            Assert.IsFalse(Array.Exists(Pixels(), p => p.r != 0));
        }

        [Test]
        public void RuntimeProjectsSnapshotAfterCameraChanges()
        {
            var world = _camera;
            var anchor = Create("Anchor");
            anchor.transform.position = Vector3.right * 50;
            using var damageText = new FloatingCombatTextSystem(world, _glyphCache, 960, 24, _glyphStyle.ReadGlyph);
            damageText.ShowNumber(150, anchor.transform.position, 1);
            Object.DestroyImmediate(anchor);
            damageText.Tick(0);
            Render();
            AssertCenter(530);
            world.transform.position += Vector3.right * 100;
            world.orthographicSize = 135;
            damageText.Tick(0);
            Render();
            AssertCenter(380);
            world.transform.position = Vector3.forward * 10;
            damageText.Tick(0);
            Render();
            Assert.IsFalse(Array.Exists(Pixels(), p => p.r != 0));
            Assert.AreEqual(1, damageText.Count);
            world.transform.position = Vector3.back * 10;
            damageText.Tick(0);
            Render();
            AssertCenter(580);
        }

        private void AssertCenter(int expected)
        {
            var pixels = Pixels();
            int left = _target.width, right = -1;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].r < 32) continue;
                left = Math.Min(left, i % _target.width);
                right = Math.Max(right, i % _target.width);
            }
            Assert.Greater(right, left);
            Assert.AreEqual(expected, (left + right) * 0.5f, 3f);
        }

        [Test]
        public void RuntimeReusesOneRendererAcrossBursts()
        {
            using (var damageText = new FloatingCombatTextSystem(_camera, _glyphCache, 960, 24, _glyphStyle.ReadGlyph))
            {
                var renderer = OwnedMesh(damageText);
                foreach (int count in new[] { 350, 1000, 350 })
                {
                    for (int i = 0; i < count; i++)
                        damageText.ShowNumber(1000 + i, new Vector3(i % 25 * 30 - 360, i / 25 * 10 - 200), 1);
                    damageText.Tick(0);
                    Render();
                    Assert.AreEqual(count, damageText.Count);
                    Assert.AreEqual(count * 16, renderer.vertexCount);
                    Assert.AreEqual(1, _scene.rootCount);
                    Assert.IsTrue(Array.Exists(Pixels(), p => p.r > 32));
                    damageText.Clear();
                    Render();
                    Assert.AreEqual(0, damageText.Count);
                    Assert.IsFalse(Array.Exists(Pixels(), p => p.r != 0));
                }
            }
            Assert.AreEqual(1, _scene.rootCount);
            Assert.IsTrue(_sprites[0] && _sprites[0].texture);
        }

        [Test]
        public void PopRiseAndFadeUseTheSameLifetime()
        {
            using var damageText = new FloatingCombatTextSystem(_camera, _glyphCache, 960, 24, _glyphStyle.ReadGlyph);
            var style = new FloatingCombatTextStyle();
            damageText.ShowNumber(150, Vector3.zero, style);
            var renderer = OwnedMesh(damageText);
            (float width, float y, byte alpha, int brightness) Frame(float delta)
            {
                damageText.Tick(delta);
                Render();
                var mesh = renderer;
                int brightness = 0;
                foreach (var pixel in Pixels()) brightness += pixel.r;
                return (mesh.bounds.size.x, mesh.bounds.center.y, mesh.colors32[0].a, brightness);
            }

            var start = Frame(0);
            var peak = Frame(0.07f);
            var settled = Frame(0.07f);
            var hold = Frame(0.28f);
            var fading = Frame(0.2f);
            Assert.That(start.width / settled.width, Is.EqualTo(0.7f).Within(0.01f));
            Assert.That(peak.width / settled.width, Is.EqualTo(1.25f).Within(0.01f));
            Assert.That(hold.y - settled.y, Is.EqualTo(24f).Within(0.1f));
            Assert.AreEqual(255, hold.alpha);
            Assert.Greater(fading.y, hold.y);
            Assert.That((int)fading.alpha, Is.InRange(1, 127));
            Assert.Greater(hold.brightness, fading.brightness);
            Assert.Greater(fading.brightness, 0);
            Assert.AreEqual(fading, Frame(0));
            damageText.Tick(1);
            Render();
            Assert.IsFalse(Array.Exists(Pixels(), p => p.r != 0));
        }

        [Test]
        public void SerializedStylesMixOnOneMeshAndKeepIndependentAges()
        {
            var styles = ScriptableObject.CreateInstance<FloatingCombatTextStyles>();
            try
            {
                var settings = new SerializedObject(styles);
                settings.FindProperty("Normal.Duration").floatValue = 1;
                settings.FindProperty("Normal.Travel").animationCurveValue = AnimationCurve.Linear(0, 0, 1, 0.5f);
                settings.FindProperty("Normal.Scale").animationCurveValue = AnimationCurve.Constant(0, 1, 1);
                settings.FindProperty("Normal.Opacity").animationCurveValue = AnimationCurve.Linear(0, 1, 1, 0);
                settings.FindProperty("Emphasis.HorizontalSpread").floatValue = 0;
                settings.FindProperty("Emphasis.Tint").colorValue = Color.red;
                settings.ApplyModifiedPropertiesWithoutUndo();
                using var damageText = new FloatingCombatTextSystem(_camera, _glyphCache, 960, styles.FontSize, _glyphStyle.ReadGlyph, styles);
                damageText.ShowNumber(88, Vector3.left * 150, styles.Normal);
                damageText.Tick(0);
                var renderer = OwnedMesh(damageText);
                float initial = renderer.vertices[0].y;
                damageText.Tick(0.25f);
                damageText.ShowNumber(88, Vector3.right * 150, styles.Emphasis);
                damageText.Tick(0.25f);
                Render();
                var mesh = renderer;
                var vertices = mesh.vertices;
                Assert.That(vertices[0].y - initial, Is.EqualTo(15).Within(0.1));
                Assert.That((vertices[10].x - vertices[8].x) / (vertices[2].x - vertices[0].x), Is.EqualTo(1.3f).Within(0.01f));
                Assert.That((int)mesh.colors32[0].a, Is.InRange(127, 128));
                Assert.AreEqual(new Color32(255, 0, 0, 255), mesh.colors32[8]);
                int white = 0, red = 0;
                var pixels = Pixels();
                for (int i = 0; i < pixels.Length; i++)
                {
                    var p = pixels[i];
                    if (i % _target.width < 480 && p.r > 32 && p.r == p.g && p.g == p.b) white++;
                    if (i % _target.width > 480 && p.r > 32 && p.g == 0 && p.b == 0) red++;
                }
                Assert.Greater(white, 10);
                Assert.Greater(red, 10);
                damageText.Tick(0.47f);
                Assert.AreEqual(1, damageText.Count);
                Assert.AreEqual(8, renderer.vertexCount);
                damageText.Tick(0.03f);
                Assert.AreEqual(0, damageText.Count);
            }
            finally
            {
                Object.DestroyImmediate(styles);
            }
        }

        [Test]
        public void RepeatedAreaHitsSpreadWithoutChangingSharedRandomState()
        {
            using var damageText = new FloatingCombatTextSystem(_camera, _glyphCache, 960, 24, _glyphStyle.ReadGlyph);
            var style = new FloatingCombatTextStyle();
            var renderer = OwnedMesh(damageText);
            var state = UnityEngine.Random.state;
            for (int hit = 0; hit < 14; hit++)
                for (int target = 0; target < 25; target++)
                    damageText.ShowNumber(150, new Vector3(target % 5 * 80, target / 5 * 80), style);
            damageText.Tick(0.35f);
            Assert.AreEqual(state, UnityEngine.Random.state);
            Render();
            var vertices = renderer.vertices;
            Assert.AreEqual(350 * 12, vertices.Length);
            Assert.AreEqual(1, _scene.rootCount);
            for (int target = 0; target < 25; target++)
            {
                float min = float.MaxValue, max = float.MinValue;
                for (int hit = 0; hit < 14; hit++)
                {
                    float x = vertices[(hit * 25 + target) * 12].x;
                    min = Mathf.Min(min, x);
                    max = Mathf.Max(max, x);
                }
                Assert.That(max - min, Is.InRange(20f, 36.01f));
            }
            damageText.Clear();
            damageText.ShowNumber(150, Vector3.zero, style);
            damageText.Tick(0.35f);
            Assert.AreEqual(vertices[0], renderer.vertices[0]);
            damageText.Tick(0.35f);
            Assert.AreEqual(0, damageText.Count);
        }

        [Test]
        public void SummaryRendersBothRowsPulsesAndFadesWithoutBlockingInput()
        {
            using (var damageSummaryOverlay = new DamageSummaryOverlay(_camera, _glyphCache, _font, 960, _styles))
            {
                var mesh = OwnedMesh(damageSummaryOverlay);
                Assert.AreEqual(1, _scene.rootCount);
                var attack = new AttackDamageSummary();
                var consumedFeedbackIds = new System.Collections.Generic.HashSet<int>();
                bool Record(int id, int value)
                {
                    if (!consumedFeedbackIds.Add(id)) return false;
                    if (attack.Add(value)) damageSummaryOverlay.Show(attack.Count, attack.Total);
                    return true;
                }
                damageSummaryOverlay.Clear();
                damageSummaryOverlay.Tick(0);
                Assert.IsFalse(damageSummaryOverlay.Visible);
                for (int i = 0; i < 126; i++) Assert.IsTrue(Record(i, 1500));
                Assert.IsFalse(Record(125, 1500));
                damageSummaryOverlay.Tick(0);
                Render();
                Assert.AreEqual(126, attack.Count);
                Assert.AreEqual(189000, attack.Total);
                Assert.AreEqual(36, mesh.vertexCount);
                var width = mesh.bounds.size.x;
                damageSummaryOverlay.Tick(3);
                Assert.AreEqual(255, mesh.colors32[0].a);
                Assert.Greater(width, mesh.bounds.size.x);
                Assert.AreEqual(new Color32(255, 218, 57, 255), mesh.colors32[12]);
                Render();
                var frame = Pixels();
                int top = 0, bottom = 0, topLabel = 0, bottomLabel = 0;
                for (int i = 0; i < frame.Length; i++)
                {
                    if (frame[i].r < 160) continue;
                    Assert.Greater(i % 960, 690);
                    if (i % 960 >= 874)
                    {
                        if (i / 960 > 194) topLabel++; else bottomLabel++;
                    }
                    else if (i / 960 > 194) top++; else bottom++;
                }
                Assert.Greater(topLabel, 20);
                Assert.Greater(bottomLabel, 20);
                Assert.Greater(top, 100);
                Assert.Greater(bottom, 100);
                damageSummaryOverlay.EndAttack();
                damageSummaryOverlay.Tick(1.2f);
                Assert.AreEqual(255, mesh.colors32[0].a);
                damageSummaryOverlay.Tick(0.125f);
                Assert.That((int)mesh.colors32[0].a, Is.InRange(127, 128));
                damageSummaryOverlay.Tick(0.13f);
                Render();
                Assert.IsFalse(Array.Exists(Pixels(), pixel => pixel.r != 0));
                Assert.AreEqual(189000, attack.Total);
                consumedFeedbackIds.Clear();
                attack.Reset();
                damageSummaryOverlay.Clear();
                for (int i = 0; i < 1000; i++) Record(i, int.MaxValue);
                damageSummaryOverlay.Tick(0);
                Render();
                Assert.AreEqual(2147483647000L, attack.Total);
                Assert.LessOrEqual(mesh.bounds.size.x, 157);
                Assert.AreEqual((4 + 13) * 4, mesh.vertexCount);
            }
            Assert.AreEqual(1, _scene.rootCount);
        }

        private void Render() => _camera.Render();

        [Test]
        public void CompareDamageTextBatches()
        {
            using var damageText = new FloatingCombatTextSystem(_camera, _glyphCache, 960, 24, _glyphStyle.ReadGlyph);
            var mesh = OwnedMesh(damageText);
            foreach (int count in new[] { 1, 14, 70, 100, 126, 150, 350, 500, 1000 })
            {
                int targets = count % 14 == 0 ? count / 14 : Math.Min(count, 25);
                for (int i = 0; i < count; i++)
                {
                    int unit = i % targets;
                    var pos = new Vector3((unit % 5 - 2) * 130 + i * 17 % 45, (unit / 5 - 2) * 85);
                    int value = 1000 + (i * 137 + 324) % 9000;
                    Reference(value, pos);
                    damageText.ShowNumber(value, pos, 0.7f);
                }
                var reference = ReferenceFrame();
                damageText.Tick(0);
                Assert.AreEqual(count * 16, mesh.vertexCount);
                Render();
                AssertSameDigits(reference, Pixels());
                damageText.Clear();
                if (count % 14 != 0) continue;
                foreach (int speed in new[] { 1, 2, 3 })
                {
                    int first = 0, end = 0;
                    float previous = 0;
                    for (int frame = 0; frame <= 36; frame += speed)
                    {
                        float time = frame * 0.05f;
                        damageText.Tick(time - previous);
                        previous = time;
                        while (end < count && end / targets * 0.08f <= time)
                        {
                            damageText.ShowNumber(1500, Vector3.zero, 0.7f + end / targets * 0.08f - time);
                            end++;
                        }
                        while (first < end && first / targets * 0.08f + 0.7f <= time + 0.00001f) first++;
                        damageText.Tick(0);
                        Assert.AreEqual((end - first) * 16, mesh.vertexCount, $"{count}×{speed} frame={frame}");
                    }
                    Assert.AreEqual(count, end);
                    Assert.AreEqual(count, first);
                }
            }
        }

        private static void AssertSameDigits(Color32[] reference, Color32[] combined)
        {
            long visible = 0, difference = 0;
            for (int i = 0; i < reference.Length; i++)
            {
                visible += reference[i].r;
                difference += Math.Abs(reference[i].r - combined[i].r);
            }
            Assert.Greater(visible, 10000L, "节点画面为空");
            Assert.Less(difference / (double)visible, 0.08, "数字的图像不一致");
        }

    }
}
