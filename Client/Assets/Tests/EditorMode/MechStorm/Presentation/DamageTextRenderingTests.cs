using System;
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
                long visible = 0, difference = 0;
                for (int i = 0; i < reference.Length; i++)
                {
                    visible += reference[i].r;
                    difference += Math.Abs(reference[i].r - combined[i].r);
                }
                Assert.Greater(visible, 10000L, "节点画面为空");
                Assert.Less(difference / (double)visible, 0.08, $"{count} 条数字的图像不一致");
            }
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
