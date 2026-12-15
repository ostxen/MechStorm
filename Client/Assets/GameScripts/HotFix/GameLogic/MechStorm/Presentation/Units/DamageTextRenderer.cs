using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MechStorm.Presentation.Units
{
    /// <summary>按原图画布排版，按图集裁边后的矩形采样。局部与汇总共用字形。</summary>
    public sealed class DamageDigitAtlas
    {
        internal readonly Vector2[] Vertices = new Vector2[40];
        internal readonly Vector2[] UV = new Vector2[40];
        internal readonly float Advance;
        internal readonly Texture Texture;

        /// <summary>数字按 0～9 排序，原图对应 Oxanium 216 px 字号。</summary>
        public DamageDigitAtlas(Sprite[] digits)
        {
            if (digits.Length != 10 || !digits[0]) throw new ArgumentException("需提供数字 0～9。", nameof(digits));
            var cell = digits[0].rect.size;
            Advance = cell.x / 216f;
            Texture = digits[0].texture;
            for (int i = 0; i < digits.Length; i++)
            {
                var sprite = digits[i];
                if (!sprite || !sprite.packed || sprite.texture != Texture || sprite.rect.size != cell ||
                    sprite.packingMode != SpritePackingMode.Rectangle || sprite.packingRotation != SpritePackingRotation.None)
                    throw new ArgumentException($"数字 {i} 需与其他数字同尺寸、同图集，且关闭旋转和紧密打包。", nameof(digits));
                var min = (sprite.textureRectOffset - cell * 0.5f) / 216f;
                var max = min + sprite.textureRect.size / 216f;
                var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
                int v = i * 4;
                Vertices[v] = min;
                Vertices[v + 1] = new Vector2(min.x, max.y);
                Vertices[v + 2] = max;
                Vertices[v + 3] = new Vector2(max.x, min.y);
                UV[v] = new Vector2(uv.x, uv.y);
                UV[v + 1] = new Vector2(uv.x, uv.w);
                UV[v + 2] = new Vector2(uv.z, uv.w);
                UV[v + 3] = new Vector2(uv.z, uv.y);
            }
        }
    }

    /// <summary>相机完成场景绘制后提交屏幕网格，预览相机手动重绘也能显示暂停帧。</summary>
    internal sealed class DamageTextRenderer : IDisposable
    {
        private readonly Camera _camera;
        private readonly DamageDigitAtlas _digits;
        private readonly Mesh _mesh;
        private readonly Material _material;
        private readonly List<Vector3> _positions = new();
        private readonly List<Vector2> _uv = new();
        private readonly List<Color32> _colors = new();
        private readonly List<int> _indices = new();
        private readonly List<int> _glyphs = new();
        internal readonly float Width;
        internal float Height => Width * _camera.pixelHeight / _camera.pixelWidth;

        /// <summary>以视口中心为原点，正式战斗沿用宽度适配，预览以原像素绘制。</summary>
        internal DamageTextRenderer(Camera camera, float width, DamageDigitAtlas digits, string name)
        {
            _camera = camera;
            Width = width;
            _digits = digits;
            _material = new Material(Shader.Find("Sprites/Default")) { mainTexture = digits.Texture, hideFlags = HideFlags.HideAndDontSave };
            _mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            _mesh.MarkDynamic();
            Camera.onPostRender += Draw;
        }

        internal Vector2 Project(Vector2 screen) => (screen - _camera.pixelRect.center) * (Width / _camera.pixelWidth);

        /// <summary>只在所属相机绘制，不在其他场景或窗口提交。</summary>
        private void Draw(Camera camera)
        {
            if (camera != _camera || _mesh.vertexCount == 0) return;
            DrawScreenMesh(_mesh, _material);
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
                if (resized) UpdateTopology(count);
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

        private void UpdateTopology(int count)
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
            _mesh.SetTriangles(_indices, 0, count / 4 * 6, 0);
        }

        public void Dispose()
        {
            Camera.onPostRender -= Draw;
            Release(_mesh);
            Release(_material);
        }

        private static void Release(Object instance)
        {
            if (Application.isPlaying) Object.Destroy(instance);
            else Object.DestroyImmediate(instance);
        }
    }
}
