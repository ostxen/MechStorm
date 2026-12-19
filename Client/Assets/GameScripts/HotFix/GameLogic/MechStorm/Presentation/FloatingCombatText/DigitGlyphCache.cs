using System;
using UnityEngine;
using UnityEngine.Sprites;

namespace MechStorm.Presentation.FloatingCombatText
{
   /// <summary>
   /// 预先计算并缓存数字 0～9 的基础顶点、图集 UV 和排版宽度，
   /// 供动态 Mesh 绘制时直接按数字查表，避免每帧重复从 Sprite 提取和计算字形数据。
   /// </summary>
    public sealed class DigitGlyphCache
    {
        /// <summary>单位字号下相对原画布中心的顶点，每个字形从左下角起按顺时针排列。</summary>
        internal readonly Vector2[] Vertices = new Vector2[40];
        /// <summary>与顶点一一对应的图集采样坐标，数字 n 从下标 n × 4 开始。</summary>
        internal readonly Vector2[] UV = new Vector2[40];
        /// <summary>单位字号下的等宽步进，按原画布宽度计算，不受透明边裁剪影响。</summary>
        internal readonly float Advance;
        /// <summary>十个字形共用的图集纹理，缓存不负责释放。</summary>
        internal readonly Texture Texture;

        /// <summary>按 0～9 顺序传入同图集、同尺寸的矩形字形，原图对应 Oxanium 216 px 字号。</summary>
        public DigitGlyphCache(Sprite[] digits)
        {
            if (digits.Length != 10 || !digits[0]) throw new ArgumentException("需提供数字 0～9。", nameof(digits));

            // 原图按 216 px 字号制作。统一换算到字号 1，绘制时就能按当前字号缩放，不必每帧重新读 Sprite。
            // 步进取原画布宽度而非裁边宽度，保证窄的 1 和宽的 8 占用相同的排版空间。
            var cell = digits[0].rect.size;
            Advance = cell.x / 216f;
            Texture = digits[0].texture;
            for (int i = 0; i < digits.Length; i++)
            {
                var sprite = digits[i];
                // 同一批数字只绑定一张纹理；四角 UV 直接取自外接矩形，要求字形按矩形打包且未旋转。
                if (!sprite || !sprite.packed || sprite.texture != Texture || sprite.rect.size != cell ||
                    sprite.packingMode != SpritePackingMode.Rectangle || sprite.packingRotation != SpritePackingRotation.None)
                    throw new ArgumentException($"数字 {i} 需与其他数字同尺寸、同图集，且关闭旋转和紧密打包。", nameof(digits));

                // 顶点描述承载图案的矩形，不是笔画轮廓。裁边偏移从原画布左下角量起，
                // 减去半个画布后才是相对排版中心的位置，避免左右留白不对称的数字发生偏移。
                var min = (sprite.textureRectOffset - cell * 0.5f) / 216f;
                var max = min + sprite.textureRect.size / 216f;
                var uv = DataUtility.GetOuterUV(sprite);

                // 同一下标配对一个顶点和一个 UV。例如数字 1 占用两个数组的下标 4～7。
                int v = i * 4;
                Vertices[v] = min;
                Vertices[v + 1] = new Vector2(min.x, max.y);
                Vertices[v + 2] = max;
                Vertices[v + 3] = new Vector2(max.x, min.y);

                // 图案来自图集中的这块区域。UV 必须与顶点同序（左下、左上、右上、右下），否则图案会翻转或扭曲。
                UV[v] = new Vector2(uv.x, uv.y);
                UV[v + 1] = new Vector2(uv.x, uv.w);
                UV[v + 2] = new Vector2(uv.z, uv.w);
                UV[v + 3] = new Vector2(uv.z, uv.y);
            }
        }
    }
}
