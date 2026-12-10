using System;

namespace ActionSequenceEditor.Presentation.Timeline
{
    /// <summary>指针事件所处的阶段。</summary>
    public enum PointerAction { Down, Move, Up, Cancel }
    /// <summary>发起操作的指针按键。</summary>
    public enum PointerButton { Primary, Secondary, Middle }
    /// <summary>时间轴输入所在区域。</summary>
    public enum TimelineRegion { Body, Ruler }
    /// <summary>时间轴支持的键盘操作。</summary>
    public enum TimelineKey { Escape, Delete, Copy, Cut, Paste, Duplicate, Save, Undo, Redo }

    /// <summary>原生事件在视图边界转换为局部坐标，不依赖全局GUI事件。</summary>
    public readonly struct PointerInput
    {
        /// <summary>触发此次输入的操作。</summary>
        public readonly PointerAction Action;
        /// <summary>此次输入使用的按键。</summary>
        public readonly PointerButton Button;
        /// <summary>视图内的指针坐标（像素）。</summary>
        public readonly float X, Y;
        /// <summary>输入事件的组合键状态。</summary>
        public readonly bool Control, Shift;
        /// <summary>输入发生的时间轴区域。</summary>
        public readonly TimelineRegion Region;
        /// <summary>用面板显示的节点或动作和将时间映射到可见区域的横坐标初始化 PointerInput。</summary>
        public PointerInput(PointerAction action, float x, float y, PointerButton button = PointerButton.Primary,
            bool control = false, bool shift = false, TimelineRegion region = TimelineRegion.Body)
        { Action = action; X = x; Y = y; Button = button; Control = control; Shift = shift; Region = region; }
    }
    /// <summary>滚动或缩放视口所需的滚轮输入。</summary>
    public readonly struct WheelInput
    {
        /// <summary>滚轮事件的位置和滚动量。</summary>
        public readonly float X, Y, Delta;
        /// <summary>用将时间映射到可见区域的横坐标和视图中的纵坐标（像素）初始化 WheelInput。</summary>
        public WheelInput(float x, float y, float delta) { X = x; Y = y; Delta = delta; }
    }
    /// <summary>时间轴快捷键及文本输入状态。</summary>
    public readonly struct KeyInput
    {
        /// <summary>用于标识当前条目或存储位置的键。</summary>
        public readonly TimelineKey Key;
        /// <summary>按键是否已经由文本控件处理。</summary>
        public readonly bool TextConsumed;
        /// <summary>用用于标识当前条目或存储位置的键和按键是否已经由文本控件处理初始化 KeyInput。</summary>
        public KeyInput(TimelineKey key, bool textConsumed = false) { Key = key; TextConsumed = textConsumed; }
    }
    /// <summary>描述时间轴的绘制尺寸和内容边距。</summary>
    public readonly struct TimelineSize
    {
        /// <summary>绘制区域宽高、行高、窗口宽度及内容缩进（像素）。</summary>
        public readonly float Width, Height, RowHeight, WindowWidth, ContentInset;
        /// <summary>初始化 TimelineSize 所需的状态。</summary>
        public TimelineSize(float width, float height, float rowHeight = 28, float windowWidth = 0, float contentInset = 0)
        {
            if (!Finite(width) || !Finite(height) || !Finite(rowHeight) || !Finite(windowWidth) || !Finite(contentInset)
                || width <= 0 || height < 0 || rowHeight <= 0 || contentInset < 0)
                throw new ArgumentOutOfRangeException(nameof(width));
            Width = width; Height = height; RowHeight = rowHeight; WindowWidth = windowWidth > 0 ? windowWidth : width; ContentInset = contentInset;
        }
        /// <summary>判断输入是否为有限数值。</summary>
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
    /// <summary>轻量几何值可复制给渲染器，不暴露领域可变对象。</summary>
    public readonly struct TimelineRect
    {
        /// <summary>矩形的左上角与宽高（像素）。</summary>
        public readonly float X, Y, Width, Height;
        /// <summary>矩形右边界（像素）。</summary>
        public float Right => X + Width;
        /// <summary>矩形下边界（像素）。</summary>
        public float Bottom => Y + Height;
        /// <summary>用将时间映射到可见区域的横坐标和视图中的纵坐标（像素）初始化 TimelineRect。</summary>
        public TimelineRect(float x, float y, float width, float height) { X = x; Y = y; Width = width; Height = height; }
        /// <summary>判断指定对象是否在集合内。</summary>
        public bool Contains(float x, float y) => x >= X && x < Right && y >= Y && y < Bottom;
        /// <summary>判断两个区域是否重叠。</summary>
        public bool Overlaps(TimelineRect other) => X < other.Right && Right > other.X && Y < other.Bottom && Bottom > other.Y;
        /// <summary>由两个端点计算矩形范围。</summary>
        public static TimelineRect Between(float x, float y, float otherX, float otherY) =>
            new TimelineRect(Math.Min(x, otherX), Math.Min(y, otherY), Math.Abs(otherX - x), Math.Abs(otherY - y));
    }
}
