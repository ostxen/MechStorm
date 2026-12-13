using System;
using MechStorm.Presentation.Units;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Stopwatch = System.Diagnostics.Stopwatch;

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
        private TMP_FontAsset _font;

        /// <summary>先移入预览场景再添加组件，避免在打开的场景中运行组件。</summary>
        private GameObject Create(string name, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(go, _scene);
            if (parent) go.transform.SetParent(parent, false);
            return go;
        }

        /// <summary>创建固定正交投影和黑色背景。</summary>
        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.NewPreviewScene();
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Layer Lab/GUI Pro-FantasyRPG/ResourcesData/Fonts/Alata-Regular SDF.asset");
            Assert.IsNotNull(_font);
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
            Object.DestroyImmediate(_target);
        }

        /// <summary>共用同一字号和字距，保证模板与节点的排版规则一致。</summary>
        private TextMeshProUGUI Label(Transform root)
        {
            var text = Create("Digits", root).AddComponent<TextMeshProUGUI>();
            text.font = _font;
            text.fontSize = 24;
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = false;
            text.enableKerning = false;
            text.raycastTarget = false;
            text.rectTransform.sizeDelta = new Vector2(256, 48);
            return text;
        }

        /// <summary>只在计时外读回像素，避免 GPU 同步影响采样。</summary>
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

        /// <summary>用固定的 UI 相机隔离战斗相机运动，验证屏幕投影而不是物体跟随。</summary>
        private Canvas DamageCanvas()
        {
            var canvas = Create("Damage canvas").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = _camera;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(960, 540);
            return canvas;
        }

        /// <summary>以 TMP 节点实际画面为参照，同时检查相同位数替换未复用过期 UV。</summary>
        [Test]
        public void RuntimeDigitsMatchLabelsAndExpireIndependently()
        {
            var canvas = DamageCanvas();
            using var presenter = new BattleDamageTextPresenter(_camera, canvas, _font, 24);
            var values = new[] { 0, 1, 150, 9999, 225143, int.MaxValue };
            var labels = new TextMeshProUGUI[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                var position = new Vector3(0, 150 - i * 60);
                labels[i] = Label(canvas.transform);
                labels[i].rectTransform.anchoredPosition = position;
                labels[i].text = values[i].ToString();
                presenter.Show(values[i], position, i == 0 ? 0.25f : 1);
            }
            Render();
            var expected = Pixels();
            foreach (var label in labels) label.gameObject.SetActive(false);
            presenter.Tick(0);
            Render();
            AssertSameDigits(expected, Pixels());
            presenter.Show(8, new Vector3(0, 150), 1.25f);
            presenter.Tick(0.25f);
            Assert.AreEqual(6, presenter.Count);
            Render();
            var replaced = Pixels();
            presenter.Tick(0.75f);
            Assert.AreEqual(1, presenter.Count);
            presenter.Tick(0.25f);
            Assert.AreEqual(0, presenter.Count);
            Render();
            Assert.IsFalse(Array.Exists(Pixels(), p => p.r != 0));
            labels[0].text = "8";
            foreach (var label in labels) label.gameObject.SetActive(true);
            Render();
            AssertSameDigits(Pixels(), replaced);
        }

        [Test]
        public void RuntimeProjectsSnapshotAfterCameraChanges()
        {
            var canvas = DamageCanvas();
            var world = Create("Battle camera").AddComponent<Camera>();
            world.CopyFrom(_camera);
            world.enabled = false;
            world.transform.position = _camera.transform.position;
            var anchor = Create("Anchor");
            anchor.transform.position = Vector3.right * 50;
            using var presenter = new BattleDamageTextPresenter(world, canvas, _font, 24);
            presenter.Show(150, anchor.transform.position, 1);
            Object.DestroyImmediate(anchor);
            presenter.Tick(0);
            Render();
            AssertCenter(530);
            world.transform.position += Vector3.right * 100;
            world.orthographicSize = 135;
            presenter.Tick(0);
            Render();
            AssertCenter(380);
            world.transform.position = Vector3.forward * 10;
            presenter.Tick(0);
            Render();
            Assert.IsFalse(Array.Exists(Pixels(), p => p.r != 0));
            Assert.AreEqual(1, presenter.Count);
            world.transform.position = Vector3.back * 10;
            presenter.Tick(0);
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
            var canvas = DamageCanvas();
            using (var presenter = new BattleDamageTextPresenter(_camera, canvas, _font, 24))
            {
                var node = canvas.transform.GetChild(0);
                var renderer = node.GetComponent<CanvasRenderer>();
                foreach (int count in new[] { 350, 1000, 350 })
                {
                    for (int i = 0; i < count; i++)
                        presenter.Show(1000 + i, new Vector3(i % 25 * 30 - 360, i / 25 * 10 - 200), 1);
                    presenter.Tick(0);
                    Render();
                    Assert.AreEqual(count, presenter.Count);
                    Assert.AreEqual(count * 16, renderer.GetMesh().vertexCount);
                    Assert.AreEqual(1, canvas.GetComponentsInChildren<CanvasRenderer>().Length);
                    Assert.IsTrue(Array.Exists(Pixels(), p => p.r > 32));
                    presenter.Clear();
                    Render();
                    Assert.AreEqual(0, presenter.Count);
                    Assert.IsFalse(Array.Exists(Pixels(), p => p.r != 0));
                }
            }
            Assert.AreEqual(0, canvas.transform.childCount);
            Assert.IsTrue(_font && _font.atlasTexture);
        }

        [Test]
        public void PopRiseAndFadeUseTheSameLifetime()
        {
            var canvas = DamageCanvas();
            using var presenter = new BattleDamageTextPresenter(_camera, canvas, _font, 24);
            var style = new DamageTextStyle();
            presenter.Show(150, Vector3.zero, style);
            var renderer = canvas.GetComponentInChildren<CanvasRenderer>();
            (float width, float y, byte alpha, int brightness) Frame(float delta)
            {
                presenter.Tick(delta);
                Render();
                var mesh = renderer.GetMesh();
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
            presenter.Tick(1);
            Render();
            Assert.IsFalse(Array.Exists(Pixels(), p => p.r != 0));
        }

        [Test]
        public void SerializedStylesMixOnOneMeshAndKeepIndependentAges()
        {
            var styles = ScriptableObject.CreateInstance<DamageTextStyles>();
            try
            {
                var settings = new SerializedObject(styles);
                settings.FindProperty("Font").objectReferenceValue = _font;
                settings.FindProperty("Normal.Duration").floatValue = 1;
                settings.FindProperty("Normal.Travel").animationCurveValue = AnimationCurve.Linear(0, 0, 1, 0.5f);
                settings.FindProperty("Normal.Scale").animationCurveValue = AnimationCurve.Constant(0, 1, 1);
                settings.FindProperty("Normal.Opacity").animationCurveValue = AnimationCurve.Linear(0, 1, 1, 0);
                settings.FindProperty("Emphasis.HorizontalSpread").floatValue = 0;
                settings.ApplyModifiedPropertiesWithoutUndo();
                var canvas = DamageCanvas();
                using var presenter = new BattleDamageTextPresenter(_camera, canvas, styles);
                presenter.Show(88, Vector3.left * 150, styles.Normal);
                presenter.Tick(0);
                var renderer = canvas.GetComponentInChildren<CanvasRenderer>();
                float initial = renderer.GetMesh().vertices[0].y;
                presenter.Tick(0.25f);
                presenter.Show(88, Vector3.right * 150, styles.Emphasis);
                presenter.Tick(0.25f);
                Render();
                var mesh = renderer.GetMesh();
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
                presenter.Tick(0.47f);
                Assert.AreEqual(1, presenter.Count);
                Assert.AreEqual(8, renderer.GetMesh().vertexCount);
                presenter.Tick(0.03f);
                Assert.AreEqual(0, presenter.Count);
            }
            finally
            {
                Object.DestroyImmediate(styles);
            }
        }

        [Test]
        public void RepeatedAreaHitsSpreadWithoutChangingSharedRandomState()
        {
            var canvas = DamageCanvas();
            using var presenter = new BattleDamageTextPresenter(_camera, canvas, _font, 24);
            var style = new DamageTextStyle();
            var renderer = canvas.GetComponentInChildren<CanvasRenderer>();
            var state = UnityEngine.Random.state;
            for (int hit = 0; hit < 14; hit++)
                for (int target = 0; target < 25; target++)
                    presenter.Show(150, new Vector3(target % 5 * 80, target / 5 * 80), style);
            presenter.Tick(0.35f);
            Assert.AreEqual(state, UnityEngine.Random.state);
            Render();
            var vertices = renderer.GetMesh().vertices;
            Assert.AreEqual(350 * 12, vertices.Length);
            Assert.AreEqual(1, canvas.GetComponentsInChildren<CanvasRenderer>().Length);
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
            presenter.Clear();
            presenter.Show(150, Vector3.zero, style);
            presenter.Tick(0.35f);
            Assert.AreEqual(vertices[0], renderer.GetMesh().vertices[0]);
            presenter.Tick(0.35f);
            Assert.AreEqual(0, presenter.Count);
        }

        [Test]
        public void SummaryRendersBothRowsPulsesAndFadesWithoutBlockingInput()
        {
            var canvas = DamageCanvas();
            var captions = AssetDatabase.LoadAssetAtPath<Font>("Assets/AssetRaw/Fonts/SourceHanSansSC-Regular.otf");
            using (var summary = new BattleComboPresenter(canvas, _font, captions))
            {
                var group = canvas.GetComponentInChildren<CanvasGroup>();
                var hits = group.transform.Find("Hits").GetComponent<TextMeshProUGUI>();
                var total = group.transform.Find("Total").GetComponent<TextMeshProUGUI>();
                Assert.IsFalse(group.blocksRaycasts);
                foreach (var text in group.GetComponentsInChildren<UnityEngine.UI.Graphic>()) Assert.IsFalse(text.raycastTarget);
                summary.BeginAttack();
                summary.Tick(0);
                Assert.IsFalse(summary.Visible);
                for (int i = 0; i < 126; i++) Assert.IsTrue(summary.TryRecord(i, 1500));
                Assert.IsFalse(summary.TryRecord(125, 1500));
                summary.Tick(0);
                Render();
                Assert.AreEqual("126", hits.text);
                Assert.AreEqual("189000", total.text);
                Assert.Greater(total.transform.localScale.x, 1);
                summary.Tick(3);
                Assert.AreEqual(1, group.alpha);
                Assert.AreEqual(1, total.transform.localScale.x);
                Render();
                var frame = Pixels();
                int top = 0, bottom = 0;
                for (int i = 0; i < frame.Length; i++)
                {
                    if (frame[i].r < 160) continue;
                    Assert.Greater(i % 960, 690);
                    if (i / 960 > 194) top++; else bottom++;
                }
                Assert.Greater(top, 100);
                Assert.Greater(bottom, 100);
                summary.EndAttack();
                summary.Tick(1.2f);
                Assert.AreEqual(1, group.alpha);
                summary.Tick(0.125f);
                Assert.That(group.alpha, Is.EqualTo(0.5f).Within(0.001f));
                summary.Tick(0.13f);
                Render();
                Assert.IsFalse(Array.Exists(Pixels(), pixel => pixel.r != 0));
                Assert.AreEqual(189000, summary.Total);
                summary.BeginAttack();
                for (int i = 0; i < 1000; i++) summary.TryRecord(i, int.MaxValue);
                summary.Tick(0);
                Render();
                Assert.AreEqual("2147483647000", total.text);
                Assert.IsFalse(total.isTextOverflowing);
                Assert.AreEqual(13, total.textInfo.characterCount);
            }
            Assert.AreEqual(0, canvas.transform.childCount);
        }

        /// <summary>一次固定容量的试验，生命周期不跨渲染方案。</summary>
        private sealed class Batch : IDisposable
        {
            /// <summary>所有数字共用的动态画布。</summary>
            private readonly Canvas _canvas;
            /// <summary>节点方案的复用槽位。</summary>
            private readonly TextMeshProUGUI[] _labels;
            /// <summary>网格方案唯一的提交节点。</summary>
            private readonly CanvasRenderer _renderer;
            /// <summary>每帧更新的集中网格。</summary>
            private readonly Mesh _mesh;
            /// <summary>从相同 TMP 字体一次性提取的数字模板。</summary>
            private readonly TMP_TextInfo _digits;
            /// <summary>活动字符位置。</summary>
            private readonly Vector3[] _positions;
            /// <summary>活动字符透明度。</summary>
            private readonly Color32[] _colors;
            /// <summary>字形图集坐标。</summary>
            private readonly Vector2[] _uv;
            /// <summary>距离场缩放与打包坐标。</summary>
            private readonly Vector2[] _uv2;
            /// <summary>四边形索引。</summary>
            private readonly int[] _indices;
            /// <summary>上一帧活动节点数。</summary>
            private int _active;

            /// <summary>建立各自独立的复用缓冲，网格方案不创建逐条节点。</summary>
            public Batch(DamageTextRenderingTests test, int capacity, bool combined)
            {
                _canvas = test.Create("Damage canvas").AddComponent<Canvas>();
                _canvas.renderMode = RenderMode.WorldSpace;
                _canvas.worldCamera = test._camera;
                _canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
                ((RectTransform)_canvas.transform).sizeDelta = new Vector2(960, 540);
                if (!combined)
                {
                    _labels = new TextMeshProUGUI[capacity];
                    for (int i = 0; i < capacity; i++) _labels[i] = test.Label(_canvas.transform);
                    _active = capacity;
                    return;
                }

                var template = test.Label(_canvas.transform);
                template.text = "0123456789";
                template.ForceMeshUpdate();
                _digits = template.textInfo;
                _renderer = test.Create("Combined digits", _canvas.transform).AddComponent<CanvasRenderer>();
                _renderer.SetMaterial(template.fontSharedMaterial, template.font.atlasTexture);
                template.gameObject.SetActive(false);
                _mesh = new Mesh();
                _mesh.MarkDynamic();
                _positions = new Vector3[capacity * 16];
                _colors = new Color32[_positions.Length];
                _uv = new Vector2[_positions.Length];
                _uv2 = new Vector2[_positions.Length];
                _indices = new int[capacity * 24];
                for (int i = 0; i < _indices.Length; i += 6)
                {
                    int v = i / 6 * 4;
                    // TMP 按左下、左上、右上、右下排列；两个三角形必须共享对角线 0–2。
                    _indices[i] = _indices[i + 5] = v;
                    _indices[i + 1] = v + 1;
                    _indices[i + 2] = _indices[i + 3] = v + 2;
                    _indices[i + 4] = v + 3;
                }
            }

            /// <summary>同一批四位数字共享出生时间、位移、分散与透明度。</summary>
            public void Draw(string[] values, int first, int end, int targets, float interval, float time)
            {
                int count = end - first;
                if (_labels != null)
                {
                    for (int i = count; i < _active; i++) _labels[i].gameObject.SetActive(false);
                    for (int i = _active; i < count; i++) _labels[i].gameObject.SetActive(true);
                }
                _active = count;
                for (int i = first; i < end; i++)
                {
                    int slot = i - first;
                    float age = time - (i / targets) * interval;
                    int unit = i % targets;
                    var pos = new Vector3((unit % 5 - 2) * 130 + i * 17 % 45, (unit / 5 - 2) * 85 + age * 90);
                    float alpha = Mathf.Clamp01((0.7f - age) * 4);
                    if (_labels != null)
                    {
                        var label = _labels[slot];
                        label.text = values[i];
                        label.rectTransform.anchoredPosition = pos;
                        label.canvasRenderer.SetAlpha(alpha);
                    }
                    else WriteDigits(slot * 16, values[i], pos, alpha);
                }
                if (_mesh == null) return;
                _mesh.Clear();
                if (count == 0)
                {
                    _renderer.SetMesh(_mesh);
                    return;
                }
                _mesh.SetVertices(_positions, 0, count * 16);
                _mesh.SetColors(_colors, 0, count * 16);
                _mesh.SetUVs(0, _uv, 0, count * 16);
                _mesh.SetUVs(1, _uv2, 0, count * 16);
                _mesh.SetTriangles(_indices, 0, count * 24, 0);
                _renderer.SetMesh(_mesh);
            }

            /// <summary>使用模板的实际顶点和字距，避免把整张字体图集等分。</summary>
            private void WriteDigits(int start, string value, Vector3 position, float alpha)
            {
                var info = _digits.characterInfo;
                var source = _digits.meshInfo[0];
                float width = 0;
                foreach (char c in value) width += info[c - '0'].xAdvance - info[c - '0'].origin;
                position.x -= width * 0.5f;
                var color = new Color32(255, 255, 255, (byte)(alpha * 255));
                foreach (char c in value)
                {
                    var glyph = info[c - '0'];
                    position.x -= glyph.origin;
                    for (int j = 0; j < 4; j++, start++)
                    {
                        int v = glyph.vertexIndex + j;
                        _positions[start] = source.vertices[v] + position;
                        _colors[start] = color;
                        _uv[start] = source.uvs0[v];
                        _uv2[start] = source.uvs2[v];
                    }
                    position.x += glyph.xAdvance;
                }
            }

            /// <summary>统计真实提交的有效字形顶点。</summary>
            public int VertexCount()
            {
                if (_mesh != null) return _mesh.vertexCount;
                int vertices = 0;
                foreach (var label in _labels)
                    if (label.gameObject.activeSelf) vertices += label.textInfo.meshInfo[0].vertexCount;
                return vertices;
            }

            /// <summary>结束本轮并释放测试所有的网格。</summary>
            public void Dispose()
            {
                Object.DestroyImmediate(_canvas.gameObject);
                if (_mesh) Object.DestroyImmediate(_mesh);
            }
        }

        /// <summary>提交完整的一帧，包含画布刷新和相机渲染，不计像素读回。</summary>
        private void Render()
        {
            Canvas.ForceUpdateCanvases();
            _camera.Render();
        }

        /// <summary>验证两种方式的图像覆盖和全部段数，而不是只比较耗时。</summary>
        [Test]
        public void CompareDamageTextBatches()
        {
            foreach (int count in new[] { 1, 14, 70, 100, 126, 150, 350, 500, 1000 })
            {
                var values = new string[count];
                for (int i = 0; i < count; i++) values[i] = (1000 + (i * 137 + 324) % 9000).ToString();
                var reference = Measure(false, values);
                var combined = Measure(true, values);
                AssertSameDigits(reference, combined);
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

        /// <summary>区分首次建批与热帧中位数，模拟间隔发射时逐帧核对存活量。</summary>
        private Color32[] Measure(bool combined, string[] values)
        {
            int count = values.Length;
            int targets = count % 14 == 0 ? count / 14 : Math.Min(count, 25);
            var samples = new double[15];
            var timer = Stopwatch.StartNew();
            using var batch = new Batch(this, count, combined);
            batch.Draw(values, 0, count, targets, 0, 0);
            Render();
            double cold = timer.Elapsed.TotalMilliseconds;
            Assert.AreEqual(16 * count, batch.VertexCount());
            var pixels = Pixels();
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < samples.Length; i++)
            {
                timer.Restart();
                batch.Draw(values, 0, count, targets, 0, (i + 1) * 0.04f);
                Render();
                samples[i] = timer.Elapsed.TotalMilliseconds;
            }
            allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
            Array.Sort(samples);
            Debug.Log($"DamageBench {(combined ? "Mesh" : "TMP")} n={count} cold={cold:F3}ms median={samples[7]:F3}ms alloc={allocated / samples.Length}B vertices={batch.VertexCount()}");
            foreach (int speed in new[] { 1, 2, 3 })
            {
                int first = 0, end = 0;
                batch.Draw(values, 0, 0, targets, 0, 0);
                Render();
                Assert.AreEqual(0, batch.VertexCount());
                if (count % 14 != 0) break;
                for (int frame = 0; frame <= 36; frame += speed)
                {
                    float time = frame * 0.05f;
                    while (end < count && end / targets * 0.08f <= time) end++;
                    while (first < end && first / targets * 0.08f + 0.7f <= time) first++;
                    batch.Draw(values, first, end, targets, 0.08f, time);
                    Render();
                    Assert.AreEqual((end - first) * 16, batch.VertexCount());
                }
                Assert.AreEqual(count, end);
                Assert.AreEqual(count, first);
            }
            return pixels;
        }
    }
}
