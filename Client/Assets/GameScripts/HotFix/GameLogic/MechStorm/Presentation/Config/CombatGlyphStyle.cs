using MechStorm.Presentation.CombatGlyph;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MechStorm.Presentation.Config
{
    /// <summary>数字按数值索引，扩展提示按整词占一个字形。</summary>
    [CreateAssetMenu(menuName = "MechStorm/Battle/Combat Glyph Style", fileName = nameof(CombatGlyphStyle))]
    public sealed class CombatGlyphStyle : ScriptableObject
    {
        /// <summary>以原始制作像素修正；零值保留原画布步进和中心对齐。</summary>
        [Serializable]
        public struct Metrics
        {
            [InspectorName("步进修正")] public float AdvanceDelta;
            [InspectorName("绘制偏移")] public Vector2 Offset;
        }

        [Serializable]
        public struct Glyph
        {
            [InspectorName("显示内容")] public string Text;
            [InspectorName("字形图片")] public Sprite Sprite;
            [InspectorName("字形度量")] public Metrics Metrics;
        }

        public const string Address = nameof(CombatGlyphStyle);
        private const int DigitCount = 10;
        [Min(1), InspectorName("制作字号")] public float SourceSize;
        [InspectorName("数字字形（0～9）")] public Sprite[] Digits = new Sprite[DigitCount];
        [InspectorName("画布中心高于基线（像素）")] public float CenterAboveBaseline;
        [InspectorName("等宽数字度量")] public Metrics DigitMetrics;
        [InspectorName("扩展字形")] public Glyph[] Extras = Array.Empty<Glyph>();
#if UNITY_EDITOR
        // 正式加载依赖源 Sprite，图集只用于在预览中核对绑定。
        public const string AssetPath = "Assets/AssetRaw/Configs/" + Address + ".asset";
        [InspectorName("字形图集")] public UnityEngine.U2D.SpriteAtlas Atlas;
#endif

        /// <summary>校验并展开为与绘制缓存一致的索引顺序，禁止用列表顺序掩盖重复词条。</summary>
        public Sprite[] GetSprites()
        {
            if (!(SourceSize >= 1) || float.IsInfinity(SourceSize))
                throw new InvalidOperationException($"{name} 制作字号无效：{SourceSize}。");
            if (Digits == null || Digits.Length != DigitCount)
                throw new InvalidOperationException($"{name} 需要按顺序配置数字 0～9。");

            var sprites = new Sprite[DigitCount + Extras.Length];
            var tokens = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < sprites.Length; i++)
            {
                bool digit = i < DigitCount;
                int extra = i - DigitCount;
                string token = digit ? i.ToString() : Extras[extra].Text;
                if (string.IsNullOrWhiteSpace(token))
                    throw new InvalidOperationException($"{name} 扩展字形 [{extra}] 显示内容为空。");
                if (!tokens.Add(token))
                    throw new InvalidOperationException($"{name} 重复配置字形「{token}」。");
                if (!digit && (uint)(token[0] - '0') < DigitCount)
                    throw new InvalidOperationException($"{name} 扩展字形「{token}」不能以数字开头，数字按单个字形解析。");

                var sprite = digit ? Digits[i] : Extras[extra].Sprite;
                if (!sprite) throw new InvalidOperationException($"{name} 字形「{token}」缺少图片。");
                if (digit && sprite.rect.size != Digits[0].rect.size)
                    throw new InvalidOperationException($"{name} 字形「{token}」必须与数字画布同尺寸。");
                sprites[i] = sprite;
            }
            return sprites;
        }

        /// <summary>数字的排版单元固定等宽；正负号和整词可独立调整。</summary>
        public CombatGlyphCache CreateCache()
        {
            var sprites = GetSprites();
            var advances = new float[sprites.Length];
            var offsets = new Vector2[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                var metrics = i < DigitCount ? DigitMetrics : Extras[i - DigitCount].Metrics;
                float advance = sprites[i].rect.width + metrics.AdvanceDelta;
                var offset = metrics.Offset + Vector2.up * CenterAboveBaseline;
                if (!(advance > 0) || float.IsInfinity(advance) || !IsFinite(offset.x) || !IsFinite(offset.y))
                    throw new InvalidOperationException($"{name} 字形 {sprites[i].name} 步进必须为正数且绘制偏移必须有限。");
                advances[i] = advance / SourceSize;
                offsets[i] = offset / SourceSize;
            }
            return new CombatGlyphCache(sprites, SourceSize, advances, offsets);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        /// <summary>整词有公共前缀时取最长匹配，不依赖 Inspector 中的排列顺序。</summary>
        public int ReadGlyph(string text, ref int offset)
        {
            int digit = text[offset] - '0';
            if ((uint)digit < DigitCount)
            {
                offset++;
                return digit;
            }
            int index = -1, length = 0;
            for (int i = 0; i < Extras.Length; i++)
            {
                string token = Extras[i].Text;
                if (token.Length <= length || token.Length > text.Length - offset || text[offset] != token[0] ||
                    string.CompareOrdinal(text, offset, token, 0, token.Length) != 0) continue;
                index = DigitCount + i;
                length = token.Length;
            }
            offset += length;
            return index;
        }
    }
}
