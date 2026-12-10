using System;

namespace ActionSequenceEditor.Presentation.Timeline
{
    /// <summary>时间与像素使用同一变换，最小宽度只影响命中和绘制，不写回作者时间。</summary>
    public readonly struct TimeTransform
    {
        /// <summary>可见起点、时间跨度、视口宽度和内容左边界。</summary>
        public readonly float Minimum, Span, Width, Left;
        /// <summary>时间与横向像素之间的缩放比例。</summary>
        public float Scale => Width / Span;
        /// <summary>用视口显示的最早时间和内容区域的左边界初始化 TimeTransform。</summary>
        public TimeTransform(float minimum, float span, float width, float left = 0)
        {
            if (float.IsNaN(minimum) || float.IsInfinity(minimum) || float.IsNaN(span) || float.IsInfinity(span) || span <= 0
                || float.IsNaN(width) || float.IsInfinity(width) || width <= 0) throw new ArgumentOutOfRangeException(nameof(span));
            Minimum = minimum; Span = span; Width = width; Left = left;
        }
        /// <summary>中间运算保留双精度，避免先舍入比例后放大远端坐标误差。</summary>
        public float X(float time) => (float)(Left + ((double)time - Minimum) / Span * Width);
        /// <summary>将视口横坐标（像素）换算为序列时间（秒）。</summary>
        public float Time(float x) => (float)(Minimum + ((double)x - Left) / Width * Span);
        /// <summary>将横向位移（像素）换算为时间差（秒）。</summary>
        public float Duration(float pixels) => (float)((double)pixels / Width * Span);
    }
}
