namespace ActionSequenceEditor.Presentation.Timeline
{
    /// <summary>视图只画主体全宽插入线，无提示文本或作者对象。</summary>
    public readonly struct InsertionIndicator
    {
        /// <summary>是否显示指示线以及放置位置是否有效。</summary>
        public readonly bool Visible, Valid;
        /// <summary>指示线的纵坐标和宽度（像素）。</summary>
        public readonly float Y, Width;
        /// <summary>指示线颜色的红色分量。</summary>
        public float Red => Valid ? .15f : .9f;
        /// <summary>指示线颜色的绿色分量。</summary>
        public float Green => Valid ? .55f : .2f;
        /// <summary>指示线颜色的蓝色分量。</summary>
        public float Blue => Valid ? 1f : .2f;
        /// <summary>用当前筛选后可见的候选项和当前输入或位置是否有效初始化 InsertionIndicator。</summary>
        public InsertionIndicator(bool visible, bool valid, float y, float width)
        { Visible = visible; Valid = valid; Y = y; Width = width; }
    }
}
