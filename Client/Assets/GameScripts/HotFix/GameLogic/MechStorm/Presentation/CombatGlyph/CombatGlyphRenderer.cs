using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MechStorm.Presentation.CombatGlyph
{
    /// <summary>相机完成场景绘制后提交屏幕网格，预览相机手动重绘也能显示暂停帧。</summary>
    internal sealed class CombatGlyphRenderer : IDisposable
    {
        private readonly Camera _camera;
        private readonly CombatGlyphCache _glyphCache;
        private readonly Mesh _mesh;
        private readonly Material _material;
        private readonly List<Vector3> _positions = new();
        private readonly List<Vector2> _uv = new();
        private readonly List<Color32> _colors = new();
        private readonly List<int> _indices = new();
        /// <summary>按绘制顺序复用槽位，不依赖飘字身份；同样数量的字形也可能换序或换图。</summary>
        private readonly List<(int Index, Vector2 Center, float Size)> _glyphs = new();
        /// <summary>列表保留峰值容量和内容，只有本帧写入的前缀参与提交。</summary>
        private int _glyphCount;
        private bool _positionsDirty, _colorsDirty, _uvDirty;

        internal readonly float Width;
        internal float Height => Width * _camera.pixelHeight / _camera.pixelWidth;

        /// <summary>以视口中心为原点，正式战斗沿用宽度适配，预览以原像素绘制。</summary>
        internal CombatGlyphRenderer(Camera camera, float width, CombatGlyphCache glyphCache, string name)
        {
            _camera = camera;
            Width = width;
            _glyphCache = glyphCache;
            _material = new Material(Shader.Find("Sprites/Default")) { mainTexture = glyphCache.Texture, hideFlags = HideFlags.HideAndDontSave };
            _mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            _mesh.MarkDynamic();
            Camera.onPostRender += OnCameraPostRender;
        }

        /// <summary>将屏幕像素坐标转换为以视口中心为原点的逻辑坐标。宽度固定，高度随视口比例变化。</summary>
        internal Vector2 ScreenToRenderPosition(Vector2 screen) => (screen - _camera.pixelRect.center) * (Width / _camera.pixelWidth);

        /// <summary>相机每次完成场景渲染后都需要绘制已有网格，即使暂停时网格数据未变。</summary>
        private void OnCameraPostRender(Camera camera)
        {
            // onPostRender 是全局事件，不能把网格画到其他相机的目标上。
            if (camera != _camera) return;
            if (_mesh.vertexCount > 0) DrawScreenMesh(_mesh, _material);
        }

        /// <summary>将已排版的网格绘制到当前相机目标，顶点以视口中心为原点，不再做世界坐标投影。</summary>
        internal void DrawScreenMesh(Mesh mesh, Material material)
        {
            // 像素投影只用于本次绘制，不能改变后续绘制使用的矩阵。
            GL.PushMatrix();
            // 投影范围与 ScreenToRenderPosition 共用逻辑宽高，避免分辨率变化时位置和尺寸错位。
            GL.LoadPixelMatrix(-Width / 2, Width / 2, -Height / 2, Height / 2);

            // DrawMeshNow 不接收材质，使用当前激活的着色器通道。
            material.SetPass(0);
            // 以视图矩阵的逆矩阵抵消此绘制路径中的相机变换，避免已投影的顶点再次平移和旋转。
            Graphics.DrawMeshNow(mesh, _camera.cameraToWorldMatrix);
            GL.PopMatrix();
        }

        /// <summary>按绘制顺序复用 CPU 缓存槽位，分别标记顶点、UV 和颜色变化，不直接修改网格。</summary>
        internal void AppendGlyph(int index, Vector2 center, float size, Color32 color)
        {
            int slot = _glyphCount++;
            int start = index * 4;
            if (slot == _glyphs.Count)
            {
                _glyphs.Add((index, center, size));
                for (int i = start; i < start + 4; i++)
                {
                    _positions.Add(center + _glyphCache.Vertices[i] * size);
                    _uv.Add(_glyphCache.UV[i]);
                    _colors.Add(color);
                }
                // 首次扩容一定改变顶点数，UpdateMesh 会完整提交。
                return;
            }

            int vertex = slot * 4;
            var previous = _glyphs[slot];
            bool changed = previous.Index != index;
            if (changed)
            {
                for (int i = 0; i < 4; i++) _uv[vertex + i] = _glyphCache.UV[start + i];
                _uvDirty = true;
            }
            // 裁边后的矩形因字形而异，换图时即使中心与字号没变也要重算。
            if (changed || previous.Size != size || !previous.Center.Equals(center))
            {
                _glyphs[slot] = (index, center, size);
                for (int i = 0; i < 4; i++) _positions[vertex + i] = center + _glyphCache.Vertices[start + i] * size;
                _positionsDirty = true;
            }
            var old = _colors[vertex];
            if (old.r == color.r && old.g == color.g && old.b == color.b && old.a == color.a) return;
            for (int i = 0; i < 4; i++) _colors[vertex + i] = color;
            _colorsDirty = true;
        }

        /// <summary>将本帧有效字形写入网格，不执行绘制。顶点数量变化时重建网格，否则只更新有变化的通道。</summary>
        internal void UpdateMesh()
        {
            // 缓存保留峰值容量，本帧只提交有效前缀，下一帧从首个槽位重新写入。
            int count = _glyphCount * 4;
            _glyphCount = 0;
            bool resized = count != _mesh.vertexCount;
            if (resized)
            {
                _mesh.Clear();
                if (count > ushort.MaxValue) _mesh.indexFormat = IndexFormat.UInt32;
            }
            if (count == 0) return;
            if (resized || _positionsDirty) _mesh.SetVertices(_positions, 0, count);
            if (resized || _colorsDirty) _mesh.SetColors(_colors, 0, count);
            if (resized || _uvDirty) _mesh.SetUVs(0, _uv, 0, count);
            if (resized) UpdateTopology(_mesh, count);
            else if (_positionsDirty) _mesh.RecalculateBounds();
            _positionsDirty = _colorsDirty = _uvDirty = false;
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
            Camera.onPostRender -= OnCameraPostRender;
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
