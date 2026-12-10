using UnityEngine;

namespace ActionSequenceEditor
{
    /// <summary>生成灰度或透明度变体，不修改共享绘制状态。</summary>
    public static class ColorExtensions
    {
        /// <summary>生成指定亮度的灰色。</summary>
        public static Color Grey(float value) {
            return new Color(value, value, value);
        }

        /// <summary>在保留颜色分量的前提下更换透明度。</summary>
        public static Color WithAlpha(this Color color, float alpha) {
            color.a = alpha;
            return color;
        }
    }
}