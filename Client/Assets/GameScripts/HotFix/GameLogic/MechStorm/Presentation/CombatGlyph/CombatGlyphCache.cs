using System;
using UnityEngine;
using UnityEngine.Sprites;

namespace MechStorm.Presentation.CombatGlyph
{
    /// <summary>预计算数字、符号与整词提示的矩形和 UV，动态 Mesh 按字形索引直接取用。</summary>
    public sealed class CombatGlyphCache
    {
        /// <summary>单位字号下相对步进中心和公共基线的顶点，每个字形从左下角起按顺时针排列。</summary>
        internal readonly Vector2[] Vertices;
        /// <summary>与顶点一一对应的图集采样坐标，字形 n 从下标 n × 4 开始。</summary>
        internal readonly Vector2[] UV;
        /// <summary>单位字号下各字形的逻辑步进。</summary>
        internal readonly float[] Advances;
        /// <summary>汇总与纯数字路径只需要等宽步进。</summary>
        internal float Advance => Advances[0];
        /// <summary>所有字形共用的图集纹理，缓存不负责释放。</summary>
        internal readonly Texture Texture;

#if UNITY_EDITOR
        /// <summary>预览辅助线使用原始画布；实际图案使用缓存中已裁边的顶点和 UV。</summary>
        public float GetAdvance(int index) => Advances[index];
        public Texture AtlasTexture => Texture;
        public Rect GetQuad(int index) => Rect.MinMaxRect(Vertices[index * 4].x, Vertices[index * 4].y,
            Vertices[index * 4 + 2].x, Vertices[index * 4 + 2].y);
        public Rect GetUV(int index) => Rect.MinMaxRect(UV[index * 4].x, UV[index * 4].y,
            UV[index * 4 + 2].x, UV[index * 4 + 2].y);
#endif

        /// <summary>缓存索引与传入的源图顺序一致，纹理由外部持有。</summary>
        internal CombatGlyphCache(Sprite[] sprites, float sourceSize, float[] advances, Vector2[] offsets)
        {
            Vertices = new Vector2[sprites.Length * 4];
            UV = new Vector2[Vertices.Length];
            Advances = advances;
            Texture = sprites[0].texture;
            for (int i = 0; i < sprites.Length; i++)
            {
                var sprite = sprites[i];
                // 同一批只绑定一张纹理，四角 UV 要求按矩形打包且未旋转。
                if (!sprite.packed || sprite.texture != Texture ||
                    sprite.packingMode != SpritePackingMode.Rectangle || sprite.packingRotation != SpritePackingRotation.None)
                    throw new ArgumentException($"{sprite.name} 需绑定同一张图集且关闭旋转和紧密打包。", nameof(sprites));

                // 先还原裁边前的画布中心，再叠加基线和美术偏移，逻辑步进不改变图案尺寸。
                var min = (sprite.textureRectOffset - sprite.rect.size * 0.5f) / sourceSize + offsets[i];
                var max = min + sprite.textureRect.size / sourceSize;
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
