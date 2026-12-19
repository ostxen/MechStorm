using System;
using System.Collections.Generic;
using UnityEngine;

namespace MechStorm.Presentation.CombatGlyph
{
    /// <summary>匹配成功推进偏移并返回字形索引，缺字返回 -1。</summary>
    public delegate int GlyphReader(string text, ref int offset);

    /// <summary>锚点对应整行的逻辑宽度，不随图案留白或绘制偏移变化。</summary>
    public enum GlyphAlignment { Left, Center, Right }

    /// <summary>同一批记录共享连续的字形区间，纯数字不占用区间。</summary>
    public sealed class CombatGlyphLayout
    {
        /// <summary>前缀可以是整个混排文本或单个符号，数字后缀直接等宽索引。</summary>
        public struct Run
        {
            internal int Start, PrefixCount;
            internal float PrefixWidth, Width;
            internal string Digits;
            public int Count => PrefixCount + Digits.Length;

            /// <summary>字距只加在相邻字形之间，整词内部不插空。</summary>
            public float Measure(float size, float spacing) => Width * size + (Count - 1) * spacing;
        }

        private readonly CombatGlyphCache _cache;
        private readonly List<(int Index, float Center)> _glyphs = new();

        public CombatGlyphLayout(CombatGlyphCache cache) => _cache = cache;

        /// <summary>汇总使用已格式化的无符号数字，不做字符串匹配。</summary>
        internal Run Number(string digits) => new() { Digits = digits, Width = digits.Length * _cache.Advance };

        /// <summary>创建时只解析一次。出错时撤回本条前缀，不影响先前的区间。</summary>
        public Run Add(string text, GlyphReader readGlyph, string digits = "")
        {
            var run = Number(digits);
            if (string.IsNullOrEmpty(text)) return run;
            run.Start = _glyphs.Count;
            for (int offset = 0; offset < text.Length;)
            {
                int start = offset;
                int index = readGlyph(text, ref offset);
                if ((uint)index >= (uint)_cache.Advances.Length || offset <= start || offset > text.Length)
                {
                    Trim(run.Start);
                    string content = text + digits;
                    throw new InvalidOperationException($"无法匹配飘字「{content}」索引 {start} 处的字形，剩余内容「{content.Substring(start)}」。");
                }
                float advance = _cache.Advances[index];
                _glyphs.Add((index, run.PrefixWidth + advance * 0.5f));
                run.PrefixWidth += advance;
            }
            run.PrefixCount = _glyphs.Count - run.Start;
            run.Width += run.PrefixWidth;
            return run;
        }

        /// <summary>只在前方记录过期时搬移，按创建顺序调用，原地压紧。</summary>
        internal void Retain(ref Run run, ref int live)
        {
            if (run.PrefixCount == 0) return;
            if (run.Start != live)
            {
                for (int i = 0; i < run.PrefixCount; i++) _glyphs[live + i] = _glyphs[run.Start + i];
                run.Start = live;
            }
            live += run.PrefixCount;
        }

        internal void Trim(int count)
        {
            if (count < _glyphs.Count) _glyphs.RemoveRange(count, _glyphs.Count - count);
        }

        /// <summary>清空后之前的混排区间失效，保留存储容量。</summary>
        public void Clear() => _glyphs.Clear();

        /// <summary>取得排版起点，渲染与编辑器辅助线共用相同锚点。</summary>
        public static float Left(in Run run, float anchor, float size, float spacing, GlyphAlignment alignment) => alignment switch
        {
            GlyphAlignment.Left => anchor,
            GlyphAlignment.Center => anchor - run.Measure(size, spacing) * 0.5f,
            GlyphAlignment.Right => anchor - run.Measure(size, spacing),
            _ => throw new ArgumentOutOfRangeException(nameof(alignment))
        };

        /// <summary>返回相对行首的逻辑中心。字形的美术偏移只影响顶点，不影响其它字形。</summary>
        public float Position(in Run run, int i, float size, float spacing, out int index)
        {
            if (i < run.PrefixCount)
            {
                var glyph = _glyphs[run.Start + i];
                index = glyph.Index;
                return glyph.Center * size + i * spacing;
            }
            int digit = i - run.PrefixCount;
            index = run.Digits[digit] - '0';
            return (run.PrefixWidth + (digit + 0.5f) * _cache.Advance) * size + i * spacing;
        }

        /// <summary>每行只测量一次，排版不持有相机、动画或业务宽度。</summary>
        internal void Append(CombatGlyphRenderer renderer, in Run run, Vector2 anchor, float size, float spacing, Color32 color,
            GlyphAlignment alignment = GlyphAlignment.Center)
        {
            float left = Left(run, anchor.x, size, spacing, alignment);
            for (int i = 0; i < run.Count; i++)
            {
                anchor.x = left + Position(run, i, size, spacing, out int index);
                renderer.AppendGlyph(index, anchor, size, color);
            }
        }
    }
}
