using MechStorm.Presentation.CombatGlyph;
using MechStorm.Presentation.Config;
using System;
using System.Globalization;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MechStorm.Presentation.DamageSummary
{
    /// <summary>显示传入的连击和累计伤害快照，不参与记录消费。</summary>
    public sealed class DamageSummaryOverlay : IDisposable
    {
        private const float PulseSeconds = 0.16f;
        private const float HoldSeconds = 1.2f;
        private const float FadeSeconds = 0.25f;
        /// <summary>待绘制快照，统计值由上游提供。</summary>
        private int _hitCount;
        /// <summary>与连击次数同一帧提交的累计值。</summary>
        private long _total;
        /// <summary>中文为动态字体，图集可能因其他窗口申请新字符而重新排版。</summary>
        private const int CaptionSize = 48;
        private readonly Font _font;
        private readonly FloatingCombatTextStyles _styles;
        private readonly Mesh _captions;
        private readonly Vector3[] _vertices = new Vector3[20];
        private readonly Vector2[] _uv = new Vector2[20];
        private readonly Color32[] _colors = new Color32[20];
        private const float NumberWidth = 157;
        private readonly CombatGlyphLayout _layout;
        private readonly CombatGlyphRenderer _renderer;
        private float _pulseAge, _finishAge, _alpha;
        private bool _finished, _dirty;
        private string _hits, _damage;
        private readonly Camera _camera;

        public bool Visible => _alpha > 0;

        public DamageSummaryOverlay(Camera camera, CombatGlyphCache glyphCache, Font captions, float width, FloatingCombatTextStyles styles)
        {
            _camera = camera;
            _font = captions;
            _styles = styles;
            _layout = new CombatGlyphLayout(glyphCache);
            _renderer = new CombatGlyphRenderer(camera, width, glyphCache, "BattleCombo");
            _captions = new Mesh { name = "BattleComboCaptions", hideFlags = HideFlags.HideAndDontSave };
            _captions.vertices = _vertices;
            var triangles = new int[30];
            for (int i = 0; i < 5; i++)
            {
                int v = i * 4, t = i * 6;
                triangles[t] = triangles[t + 5] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = triangles[t + 3] = v + 2;
                triangles[t + 4] = v + 3;
            }
            _captions.triangles = triangles;
            Camera.onPostRender += DrawCaptions;
        }

        /// <summary>每次取当前字形 UV，不持有字体内部会被替换的贴图。</summary>
        private void DrawCaptions(Camera camera)
        {
            if (camera != _camera || !Visible) return;
            _font.RequestCharactersInTexture("连击总伤害", CaptionSize);
            float x = _renderer.Width / 2 - 86, y = -0.14f * _renderer.Height;
            AppendCaption("连击", 0, x, y + 20, 22);
            AppendCaption("总伤害", 8, x, y - 25, 17);
            _captions.vertices = _vertices;
            _captions.uv = _uv;
            _captions.colors32 = _colors;
            _renderer.DrawScreenMesh(_captions, _font.material);
        }

        /// <summary>保留配置透明度，与本次攻击的淡出进度相乘。</summary>
        private Color32 Fade(Color tint)
        {
            tint.a *= _alpha;
            return tint;
        }

        private void AppendCaption(string title, int v, float x, float y, float size)
        {
            float scale = size / CaptionSize;
            var color = Fade(_styles.CaptionTint);
            foreach (char c in title)
            {
                if (!_font.GetCharacterInfo(c, out var glyph, CaptionSize)) throw new InvalidOperationException($"汇总标签缺少字形 {c}");
                float left = x + glyph.minX * scale, right = x + glyph.maxX * scale;
                float bottom = y - size * 0.38f + glyph.minY * scale, top = bottom + glyph.glyphHeight * scale;
                _vertices[v] = new Vector3(left, bottom);
                _vertices[v + 1] = new Vector3(left, top);
                _vertices[v + 2] = new Vector3(right, top);
                _vertices[v + 3] = new Vector3(right, bottom);
                _uv[v] = glyph.uvBottomLeft;
                _uv[v + 1] = glyph.uvTopLeft;
                _uv[v + 2] = glyph.uvTopRight;
                _uv[v + 3] = glyph.uvBottomRight;
                for (int i = 0; i < 4; i++) _colors[v++] = color;
                x += glyph.advance * scale;
            }
        }

        /// <summary>清除上一轮的显示状态。</summary>
        public void Clear()
        {
            _dirty = _finished = false;
            _alpha = 0;
            _renderer.UpdateMesh();
        }

        /// <summary>同帧多段只在 Tick 中格式化最后一次快照。</summary>
        public void Show(int hits, long total)
        {
            _hitCount = hits;
            _total = total;
            _dirty = true;
            _pulseAge = 0;
        }

        /// <summary>仅显式结束才启动保留时间，长段间隔不应触发淡出。</summary>
        public void EndAttack()
        {
            if (_finished) return;
            _finished = true;
            _finishAge = 0;
        }

        /// <summary>同帧先提交全部记录再刷新一次，动画不逐条排队。</summary>
        public void Tick(float deltaTime)
        {
            if (_dirty)
            {
                _hits = _hitCount.ToString(CultureInfo.InvariantCulture);
                _damage = _total.ToString(CultureInfo.InvariantCulture);
                _alpha = 1;
                _dirty = false;
            }
            if (!Visible) return;
            _pulseAge += deltaTime;
            float remaining = 1 - Mathf.Clamp01(_pulseAge / PulseSeconds);
            float pulse = 1 + 0.14f * remaining * remaining;
            if (_finished)
            {
                _finishAge += deltaTime;
                _alpha = 1 - Mathf.Clamp01((_finishAge - HoldSeconds) / FadeSeconds);
            }
            if (Visible)
            {
                float x = _renderer.Width / 2 - 92, y = -0.14f * _renderer.Height;
                AppendRow(_hits, new Vector2(x, y + 24), 50 * pulse, Fade(_styles.HitsTint));
                AppendRow(_damage, new Vector2(x, y - 23), 34 * pulse, Fade(_styles.TotalTint));
            }
            _renderer.UpdateMesh();
        }

        /// <summary>两行共用右端锚点，长数字只在汇总栏内等比压缩。</summary>
        private void AppendRow(string digits, Vector2 right, float size, Color32 color)
        {
            var run = _layout.Number(digits);
            size = Mathf.Min(size, NumberWidth / run.Measure(1, 0));
            _layout.Append(_renderer, run, right, size, 0, color, GlyphAlignment.Right);
        }

        public void Dispose()
        {
            Camera.onPostRender -= DrawCaptions;
            _renderer.Dispose();
            if (Application.isPlaying) Object.Destroy(_captions);
            else Object.DestroyImmediate(_captions);
        }
    }
}
