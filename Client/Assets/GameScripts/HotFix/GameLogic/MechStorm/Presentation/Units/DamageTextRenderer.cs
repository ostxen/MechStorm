using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MechStorm.Presentation.Units
{
    /// <summary>共享 TMP 字形和绘制节点，动画不改变图集坐标和三角形拓扑。</summary>
    internal sealed class DamageTextRenderer : IDisposable
    {
        private readonly Canvas _canvas;
        private readonly RectTransform _rect;
        private readonly CanvasRenderer _renderer;
        private readonly Mesh _mesh;
        private readonly TMP_TextInfo _digits;
        private readonly List<Vector3> _positions = new();
        private readonly List<Vector2> _uv = new();
        private readonly List<Vector2> _sdf = new();
        private readonly List<Color32> _colors = new();
        private readonly List<int> _indices = new();
        private readonly List<int> _glyphs = new();

        public DamageTextRenderer(Canvas canvas, TMP_FontAsset font, float fontSize)
        {
            if (fontSize <= 0) throw new ArgumentOutOfRangeException(nameof(fontSize));
            const string digits = "0123456789";
            foreach (char c in digits)
                if (!font.characterLookupTable.TryGetValue(c, out var glyph) || glyph.glyph.atlasIndex != 0)
                    throw new ArgumentException($"字体 {font.name} 的主图集缺少数字 {c}。", nameof(font));

            _canvas = canvas;
            _rect = new GameObject("BattleDamageText", typeof(RectTransform)).GetComponent<RectTransform>();
            _rect.SetParent(canvas.transform, false);
            _rect.anchorMin = Vector2.zero;
            _rect.anchorMax = Vector2.one;
            _rect.sizeDelta = Vector2.zero;
            _renderer = _rect.gameObject.AddComponent<CanvasRenderer>();

            // 只采样一次 TMP 排版，保留各数字的实际字距、基线和距离场参数。
            var source = new GameObject("DigitTemplate", typeof(RectTransform));
            source.transform.SetParent(_rect, false);
            var template = source.AddComponent<TextMeshProUGUI>();
            template.raycastTarget = false;
            template.font = font;
            template.fontSize = fontSize;
            template.alignment = TextAlignmentOptions.Center;
            template.enableWordWrapping = false;
            template.enableKerning = false;
            template.rectTransform.sizeDelta = new Vector2(fontSize * 16, fontSize * 2);
            template.text = digits;
            template.ForceMeshUpdate();
            _digits = template.textInfo;
            _renderer.SetMaterial(template.fontSharedMaterial, font.atlasTexture);
            source.SetActive(false);
            _mesh = new Mesh { name = "BattleDamageText" };
            _mesh.MarkDynamic();
        }

        public void Append(string digits, Vector2 screen, Vector2 offset, float scale, float spacing, Color32 color)
        {
            var camera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, screen, camera, out var point)) return;
            var characters = _digits.characterInfo;
            var source = _digits.meshInfo[0];
            Vector3 center = point + offset;
            float pen = -spacing * (digits.Length - 1) * 0.5f;
            foreach (char c in digits)
            {
                ref var glyph = ref characters[c - '0'];
                pen -= (glyph.xAdvance - glyph.origin) * 0.5f;
            }
            foreach (char c in digits)
            {
                ref var glyph = ref characters[c - '0'];
                _glyphs.Add(glyph.vertexIndex);
                pen -= glyph.origin;
                for (int v = glyph.vertexIndex; v < glyph.vertexIndex + 4; v++)
                {
                    var vertex = source.vertices[v];
                    vertex.x += pen;
                    _positions.Add(center + vertex * scale);
                    _colors.Add(color);
                    // TMP 把带符号的 SDF 缩放存放在第二组 UV 的 y 分量，随字形同步缩放。
                    var sdf = source.uvs2[v];
                    sdf.y *= scale;
                    _sdf.Add(sdf);
                }
                pen += glyph.xAdvance + spacing;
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
                _mesh.SetUVs(1, _sdf);
                if (layoutDirty || resized) UpdateGlyphs();
                if (resized) UpdateTopology(count);
            }
            _renderer.SetMesh(_mesh);
            _positions.Clear();
            _colors.Clear();
            _sdf.Clear();
            _glyphs.Clear();
        }

        private void UpdateGlyphs()
        {
            _uv.Clear();
            var source = _digits.meshInfo[0];
            foreach (int start in _glyphs)
            {
                for (int v = start; v < start + 4; v++)
                {
                    _uv.Add(source.uvs0[v]);
                }
            }
            _mesh.SetUVs(0, _uv);
        }

        private void UpdateTopology(int count)
        {
            for (int v = _indices.Count / 6 * 4; v < count; v += 4)
            {
                // TMP 顶点按左下、左上、右上、右下排列。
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
            if (_rect)
            {
                _rect.gameObject.SetActive(false);
                Release(_rect.gameObject);
            }
            if (_mesh) Release(_mesh);
        }

        private static void Release(Object instance)
        {
            if (Application.isPlaying) Object.Destroy(instance);
            else Object.DestroyImmediate(instance);
        }
    }
}
