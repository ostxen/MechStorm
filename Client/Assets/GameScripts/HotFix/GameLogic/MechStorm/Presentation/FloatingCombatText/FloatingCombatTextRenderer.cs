using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MechStorm.Presentation.FloatingCombatText
{
    /// <summary>相机完成场景绘制后提交屏幕网格，预览相机手动重绘也能显示暂停帧。</summary>
    internal sealed class FloatingCombatTextRenderer : IDisposable
    {
        private readonly Camera _camera;
        private readonly DigitGlyphCache _digits;
        private readonly Mesh _mesh;
        private readonly Material _material;
        private readonly List<Vector3> _positions = new();
        private readonly List<Vector2> _uv = new();
        private readonly List<Color32> _colors = new();
        private readonly List<int> _indices = new();
        private readonly List<int> _glyphs = new();
        /// <summary>文字在相机提交时再取 UV，防止动态字体重排后采到旧位置。</summary>
        private readonly struct Label
        {
            internal readonly string Text;
            internal readonly Vector2 Center;
            internal readonly float Size, Spacing;
            internal readonly Color32 Color;

            internal Label(string text, Vector2 center, float size, float spacing, Color32 color)
            {
                Text = text;
                Center = center;
                Size = size;
                Spacing = spacing;
                Color = color;
            }
        }

        /// <summary>所有比例共用一个字体采样字号，缩放只影响顶点。</summary>
        private const int GlyphSize = 48;
        private readonly Font _font;
        /// <summary>相机回调前保留本帧的文本快照，不保存可能失效的动态字形。</summary>
        private readonly List<Label> _labels = new();
        private Mesh _textMesh;
        private int _textVertices;

        /// <summary>每次 Tick 重建可见文字；相机重复绘制时仍可读取同一帧。</summary>
        internal void BeginFrame() => _labels.Clear();

        internal void AppendText(string text, Vector2 center, float size, float spacing, Color32 color)
        {
            _labels.Add(new Label(text, center, size, spacing, color));
        }

        /// <summary>符号占一个数字格，数值部分保持原图集字形。</summary>
        internal void AppendNumber(string digits, string sign, Vector2 center, float size, float spacing, Color32 color)
        {
            if (sign != null)
            {
                float halfStep = (_digits.Advance * size + spacing) * 0.5f;
                AppendText(sign, center - Vector2.right * (digits.Length * halfStep), size, 0, color);
                center.x += halfStep;
            }
            Append(digits, center, size, spacing, color);
        }

        /// <summary>先申请本帧全部字形，再拼成一个独立字体网格。复用数字提交后的暂存列表。</summary>
        private void DrawLabels()
        {
            if (!_textMesh)
            {
                _textMesh = new Mesh { name = "FloatingCombatLabels", hideFlags = HideFlags.HideAndDontSave };
                _textMesh.MarkDynamic();
            }
            foreach (var label in _labels) _font.RequestCharactersInTexture(label.Text, GlyphSize);
            _uv.Clear();
            foreach (var label in _labels)
            {
                float scale = label.Size / GlyphSize;
                float width = -label.Spacing;
                foreach (char c in label.Text)
                {
                    if (_font.GetCharacterInfo(c, out var metrics, GlyphSize)) width += metrics.advance * scale + label.Spacing;
                }
                float x = label.Center.x - width * 0.5f;
                float baseline = label.Center.y - label.Size * 0.38f;
                foreach (char c in label.Text)
                {
                    if (!_font.GetCharacterInfo(c, out var glyph, GlyphSize)) continue;
                    float left = x + glyph.minX * scale, right = x + glyph.maxX * scale;
                    float bottom = baseline + glyph.minY * scale, top = baseline + glyph.maxY * scale;
                    _positions.Add(new Vector3(left, bottom));
                    _positions.Add(new Vector3(left, top));
                    _positions.Add(new Vector3(right, top));
                    _positions.Add(new Vector3(right, bottom));
                    _uv.Add(glyph.uvBottomLeft);
                    _uv.Add(glyph.uvTopLeft);
                    _uv.Add(glyph.uvTopRight);
                    _uv.Add(glyph.uvBottomRight);
                    for (int i = 0; i < 4; i++) _colors.Add(label.Color);
                    x += glyph.advance * scale + label.Spacing;
                }
            }
            int count = _positions.Count;
            if (count == 0) return;
            bool resized = count != _textVertices;
            if (resized)
            {
                _textMesh.Clear();
                if (count > ushort.MaxValue) _textMesh.indexFormat = IndexFormat.UInt32;
                _textVertices = count;
            }
            _textMesh.SetVertices(_positions);
            _textMesh.SetColors(_colors);
            _textMesh.SetUVs(0, _uv);
            if (resized) UpdateTopology(_textMesh, count);
            else _textMesh.RecalculateBounds();
            _positions.Clear();
            _colors.Clear();
            DrawScreenMesh(_textMesh, _font.material);
        }

        internal readonly float Width;
        internal float Height => Width * _camera.pixelHeight / _camera.pixelWidth;

        /// <summary>以视口中心为原点，正式战斗沿用宽度适配，预览以原像素绘制。</summary>
        internal FloatingCombatTextRenderer(Camera camera, float width, DigitGlyphCache digits, string name, Font font = null)
        {
            _camera = camera;
            Width = width;
            _digits = digits;
            _font = font;
            _material = new Material(Shader.Find("Sprites/Default")) { mainTexture = digits.Texture, hideFlags = HideFlags.HideAndDontSave };
            _mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            _mesh.MarkDynamic();
            Camera.onPostRender += Draw;
        }

        internal Vector2 Project(Vector2 screen) => (screen - _camera.pixelRect.center) * (Width / _camera.pixelWidth);

        /// <summary>只在所属相机绘制，不在其他场景或窗口提交。</summary>
        private void Draw(Camera camera)
        {
            if (camera != _camera) return;
            if (_mesh.vertexCount > 0) DrawScreenMesh(_mesh, _material);
            if (_labels.Count > 0) DrawLabels();
        }

        /// <summary>像素投影下 DrawMeshNow 仍应用相机视图矩阵，抵消它，避免重复平移和旋转。</summary>
        internal void DrawScreenMesh(Mesh mesh, Material material)
        {
            GL.PushMatrix();
            GL.LoadPixelMatrix(-Width / 2, Width / 2, -Height / 2, Height / 2);
            material.SetPass(0);
            Graphics.DrawMeshNow(mesh, _camera.cameraToWorldMatrix);
            GL.PopMatrix();
        }

        /// <summary>汇总按右端对齐，过长时按完整位数等比缩放。</summary>
        internal void AppendRight(string digits, Vector2 right, float size, Color32 color)
        {
            float cells = digits.Length * _digits.Advance;
            size = Mathf.Min(size, 157 / cells);
            right.x -= cells * size / 2;
            Append(digits, right, size, 0, color);
        }

        internal void Append(string digits, Vector2 center, float size, float spacing, Color32 color)
        {
            float step = _digits.Advance * size + spacing;
            center.x -= step * (digits.Length - 1) * 0.5f;
            foreach (char c in digits)
            {
                int start = (c - '0') * 4;
                _glyphs.Add(start);
                for (int i = start; i < start + 4; i++)
                {
                    _positions.Add(center + _digits.Vertices[i] * size);
                    _colors.Add(color);
                }
                center.x += step;
            }
        }

        public void Submit(bool layoutDirty)
        {
            int count = _positions.Count;
            if (count == 0)
            {
                if (_mesh.vertexCount == 0) return;
                _mesh.Clear();
            }
            else
            {
                bool resized = count != _mesh.vertexCount;
                if (resized)
                {
                    _mesh.Clear();
                    if (count > ushort.MaxValue) _mesh.indexFormat = IndexFormat.UInt32;
                }
                _mesh.SetVertices(_positions);
                _mesh.SetColors(_colors);
                if (layoutDirty || resized) UpdateGlyphs();
                if (resized) UpdateTopology(_mesh, count);
                else _mesh.RecalculateBounds();
            }
            _positions.Clear();
            _colors.Clear();
            _glyphs.Clear();
        }

        private void UpdateGlyphs()
        {
            _uv.Clear();
            foreach (int start in _glyphs)
            {
                for (int v = start; v < start + 4; v++)
                {
                    _uv.Add(_digits.UV[v]);
                }
            }
            _mesh.SetUVs(0, _uv);
        }

        private void UpdateTopology(Mesh mesh, int count)
        {
            for (int v = _indices.Count / 6 * 4; v < count; v += 4)
            {
                // 顶点按左下、左上、右上、右下排列。
                _indices.Add(v);
                _indices.Add(v + 1);
                _indices.Add(v + 2);
                _indices.Add(v + 2);
                _indices.Add(v + 3);
                _indices.Add(v);
            }
            mesh.SetTriangles(_indices, 0, count / 4 * 6, 0);
        }

        public void Dispose()
        {
            Camera.onPostRender -= Draw;
            Release(_mesh);
            if (_textMesh) Release(_textMesh);
            Release(_material);
        }

        private static void Release(Object instance)
        {
            if (Application.isPlaying) Object.Destroy(instance);
            else Object.DestroyImmediate(instance);
        }
    }
}
