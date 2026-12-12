using System;
using ActionSequenceEditor.Presentation;

namespace ActionSequenceEditor
{
    /// <summary>扩展读取显示值并向宿主提交有限意图，不取得作者图、路径或默认宿主。</summary>
    public sealed class SequenceViewContext
    {
        /// <summary>读取显示快照的回调。</summary>
        private readonly Func<SequenceViewSnapshot> capture;
        /// <summary>宿主负责定位和通知所有时间轴。</summary>
        private readonly Action<float> seek;
        /// <summary>宿主负责解析唯一目标轨、校验并提交事务。</summary>
        private readonly Func<Type, Type, float, string> addPoint;
        /// <summary>无需构造字段快照即可判断时间轴是否需要重绘。</summary>
        private readonly Func<(long, float, bool)> status;
        /// <summary>宿主版本、播放头及未提交手势状态；只读上下文没有变更通知。</summary>
        public (long Version, float Time, bool Editing) Status => status?.Invoke() ?? (0L, 0f, true);
        /// <summary>记录当前内容供稍后读取或还原。</summary>
        public SequenceViewSnapshot Capture() => capture();

        /// <summary>用读取显示快照的回调初始化 SequenceViewContext。</summary>
        public SequenceViewContext(Func<SequenceViewSnapshot> capture) : this(capture, null, null, null) { }

        /// <summary>只有装配层能提供编辑命令，独立快照上下文保持只读。</summary>
        internal SequenceViewContext(Func<SequenceViewSnapshot> capture, Action<float> seek, Func<Type, Type, float, string> addPoint,
            Func<(long, float, bool)> status)
        {
            this.capture = capture ?? throw new ArgumentNullException(nameof(capture));
            this.seek = seek;
            this.addPoint = addPoint;
            this.status = status;
        }

        /// <summary>暂停播放并定位到序列秒数。</summary>
        public void Seek(float time) => seek?.Invoke(time);

        /// <summary>优先使用已选轨或已选片段所属轨；无选择时必须只有一条启用轨。</summary>
        public string AddPoint<TTrack, TPoint>(float time) where TTrack : Model.ActionTrack where TPoint : Model.PointClip
            => addPoint == null ? "当前预览为只读。" : addPoint(typeof(TTrack), typeof(TPoint), time);
    }
}
