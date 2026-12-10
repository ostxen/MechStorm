namespace ActionSequenceEditor.Presentation
{
    /// <summary>片段时序面板可报告的问题。</summary>
    public enum ClipPropertyWarning { None, Outside, StartBeforeParent, EndAfterParent }

    /// <summary>原生时间与混合控件仅消费值快照，不遍历片段邻居或父对象。</summary>
    public sealed class ClipPropertyState
    {
        /// <summary>当前输入或位置是否有效。</summary>
        public bool Valid { get; }
        /// <summary>是否允许改变片段时长。</summary>
        public bool Scalable { get; }
        /// <summary>是否显示时间范围控件。</summary>
        public bool ShowRange { get; }
        /// <summary>起始时间（秒）。</summary>
        public float Start { get; }
        /// <summary>结束时间（秒）。</summary>
        public float End { get; }
        /// <summary>时间轴上的时长（秒）。</summary>
        public float Length => End - Start;
        /// <summary>允许的最小值。</summary>
        public float Minimum { get; }
        /// <summary>允许的最大值。</summary>
        public float Maximum { get; }
        /// <summary>点片段可移动到的最晚时间。</summary>
        public float PointMaximum { get; }
        /// <summary>是否允许编辑淡入。</summary>
        public bool BlendInEnabled { get; }
        /// <summary>是否允许编辑淡出。</summary>
        public bool BlendOutEnabled { get; }
        /// <summary>片段淡入时长（秒）。</summary>
        public float BlendIn { get; }
        /// <summary>片段淡出时长（秒）。</summary>
        public float BlendOut { get; }
        /// <summary>允许的最大淡入时长（秒）。</summary>
        public float BlendInMaximum { get; }
        /// <summary>允许的最大淡出时长（秒）。</summary>
        public float BlendOutMaximum { get; }
        /// <summary>将片段时序问题转换为当前语言的说明。</summary>
        public ClipPropertyWarning Warning { get; }

        /// <summary>用当前输入或位置是否有效和是否允许改变片段时长初始化 ClipPropertyState。</summary>
        public ClipPropertyState(bool valid, bool scalable, bool showRange, float start, float end,
            float minimum, float maximum, float pointMaximum, bool blendInEnabled, bool blendOutEnabled,
            float blendIn, float blendOut, float blendInMaximum, float blendOutMaximum, ClipPropertyWarning warning)
        {
            Valid = valid; Scalable = scalable; ShowRange = showRange; Start = start; End = end;
            Minimum = minimum; Maximum = maximum; PointMaximum = pointMaximum;
            BlendInEnabled = blendInEnabled; BlendOutEnabled = blendOutEnabled;
            BlendIn = blendIn; BlendOut = blendOut; BlendInMaximum = blendInMaximum; BlendOutMaximum = blendOutMaximum; Warning = warning;
        }
    }
}
