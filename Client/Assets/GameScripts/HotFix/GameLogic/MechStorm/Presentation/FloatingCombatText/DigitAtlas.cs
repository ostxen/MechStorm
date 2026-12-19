using System;
using UnityEngine;

namespace MechStorm.Presentation.FloatingCombatText
{
    /// <summary>按原图画布排版，按图集裁边后的矩形采样。局部与汇总共用字形。</summary>
    public sealed class DigitAtlas
    {
        internal readonly Vector2[] Vertices = new Vector2[40];
        internal readonly Vector2[] UV = new Vector2[40];
        internal readonly float Advance;
        internal readonly Texture Texture;

        /// <summary>数字按 0～9 排序，原图对应 Oxanium 216 px 字号。</summary>
        public DigitAtlas(Sprite[] digits)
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
}
