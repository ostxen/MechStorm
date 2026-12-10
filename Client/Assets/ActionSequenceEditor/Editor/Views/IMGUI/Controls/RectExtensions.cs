using UnityEngine;

namespace ActionSequenceEditor.Views.IMGUI
{
    /// <summary>计算原生控件在行内的垂直对齐位置。</summary>
    public static class RectExtensions
    {
        /// <summary>计算控件在指定行内垂直居中时的顶边坐标。</summary>
        public static float GetY(this Rect rect, float height, float lineHeight = Styles.LineHeight)
        {
            return rect.y + (lineHeight - height) * 0.5f;
        }
    }
}