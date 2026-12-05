namespace MechStorm.Presentation.Board
{
    /// <summary>描述单格标记相对格宽的形状，使样式适用于不同棋盘尺寸。</summary>
    public readonly struct GridOverlayCellShape
    {
        /// <summary>主体半宽，以格宽为单位。</summary>
        public readonly float HalfSize;
        /// <summary>主体圆角半径，以格宽为单位。</summary>
        public readonly float Radius;
        /// <summary>内描边宽度，以格宽为单位。</summary>
        public readonly float Stroke;
        /// <summary>主体与外短线的净距，以格宽为单位。</summary>
        public readonly float AccentGap;
        /// <summary>外短线长度，以格宽为单位。</summary>
        public readonly float AccentLength;
        /// <summary>外短线宽度，以格宽为单位；零表示不绘制。</summary>
        public readonly float AccentWidth;
        /// <summary>外短线颜色。</summary>
        public readonly UnityEngine.Color AccentColor;

        /// <summary>定义圆角主体和外短线的尺寸；短线宽度为零表示仅绘制主体。</summary>
        public GridOverlayCellShape(float halfSize, float radius, float stroke, float accentGap = 0,
            float accentLength = 0, float accentWidth = 0, UnityEngine.Color accentColor = default)
        {
            HalfSize = halfSize;
            Radius = radius;
            Stroke = stroke;
            AccentGap = accentGap;
            AccentLength = accentLength;
            AccentWidth = accentWidth;
            AccentColor = accentColor;
        }
    }
}
