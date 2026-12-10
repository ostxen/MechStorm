using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ActionSequenceEditor.Presentation;

namespace ActionSequenceEditor.Samples
{
    /// <summary>一次采样的显示结果。窗口只拿到曲线求值后的数值，不持有可编辑的片段。</summary>
    public sealed class SampleState
    {
        /// <summary>是否有可展示的样例序列。</summary>
        public bool Available { get; }
        /// <summary>时间轴位置（秒）。</summary>
        public float Time { get; }
        /// <summary>时间轴上的时长（秒）。</summary>
        public float Length { get; }
        /// <summary>预览窗口使用的背景色。</summary>
        public Color Background { get; }
        /// <summary>当前时间对应的区间样例。</summary>
        public IReadOnlyList<SampleIntervalState> Intervals { get; }
        /// <summary>当前时间对应的循环样例。</summary>
        public IReadOnlyList<SampleLoopState> Loops { get; }
        /// <summary>预览中展示的标记。</summary>
        public IReadOnlyList<SampleMarkerState> Markers { get; }
        /// <summary>用当前时间对应的区间样例和当前时间对应的循环样例初始化 SampleState。</summary>
        internal SampleState(SequenceViewSnapshot sequenceState, SampleIntervalState[] intervals,
            SampleLoopState[] loops, SampleMarkerState[] markers)
        {
            Available = sequenceState.Type == typeof(SampleSequence); Time = sequenceState.Time; Length = sequenceState.Length;
            Background = sequenceState.Sequence?.Field<Color>(nameof(SampleSequence.Background)) ?? default;
            Intervals = Array.AsReadOnly(intervals); Loops = Array.AsReadOnly(loops); Markers = Array.AsReadOnly(markers);
        }
    }

    /// <summary>Progress 是列表显示的时间进度；Position 是曲线求值后的色块位置。</summary>
    public readonly struct SampleIntervalState
    {
        /// <summary>描述当前样例的标题。</summary>
        public string Caption { get; }
        /// <summary>区间样例的播放进度。</summary>
        public float Progress { get; }
        /// <summary>预览对象的显示位置。</summary>
        public float Position { get; }
        /// <summary>预览对象的颜色。</summary>
        public Color Tint { get; }
        /// <summary>样例的位置或时间偏移。</summary>
        public Vector3 Offset { get; }
        /// <summary>用处理片段移动和缩放的手势和计算或读取时间的位置初始化 SampleIntervalState。</summary>
        internal SampleIntervalState(SequenceNodeSnapshot clip, float time)
        {
            Caption = clip.Field<string>(nameof(FeatureSampleInterval.Caption)); Offset = clip.Field<Vector3>(nameof(FeatureSampleInterval.Offset));
            Progress = Mathf.Clamp01((time - clip.Start) / clip.Length);
            var curve = clip.Field<AnimationCurve>(nameof(FeatureSampleInterval.Curve));
            Position = Mathf.Clamp01(curve == null ? Progress : curve.Evaluate(Progress));
            var tint = clip.Field<Color>(nameof(FeatureSampleInterval.Tint));
            tint.a *= Mathf.Clamp01(clip.Weight) * Mathf.Clamp01(clip.Field<float>(nameof(FeatureSampleInterval.Gain)));
            Tint = tint;
        }
    }

    /// <summary>Time 是源内容在本轮内的秒数，不是时间轴上的绝对秒数。</summary>
    public readonly struct SampleLoopState
    {
        /// <summary>描述当前样例的标题。</summary>
        public string Caption { get; }
        /// <summary>当前循环的轮次。</summary>
        public int Iteration { get; }
        /// <summary>时间轴位置（秒）。</summary>
        public float Time { get; }
        /// <summary>用处理片段移动和缩放的手势和计算或读取时间的位置初始化 SampleLoopState。</summary>
        internal SampleLoopState(SequenceNodeSnapshot clip, float time)
        {
            Caption = clip.Field<string>(nameof(FeatureSampleLoop.Caption));
            var local = (time - clip.Start - clip.LoopOffset) * clip.LoopSpeed;
            Iteration = Mathf.FloorToInt(local / clip.LoopLength) + 1;
            Time = Mathf.Repeat(local, clip.LoopLength);
        }
    }

    /// <summary>保存样例时间标记的显示信息。</summary>
    public readonly struct SampleMarkerState
    {
        /// <summary>时间轴位置（秒）。</summary>
        public float Time { get; }
        /// <summary>向用户显示的消息。</summary>
        public string Message { get; }
        /// <summary>供样例预览展示的标记编号。</summary>
        public int Code { get; }
        /// <summary>用处理片段移动和缩放的手势初始化 SampleMarkerState。</summary>
        internal SampleMarkerState(SequenceNodeSnapshot clip)
        { Time = clip.Start; Message = clip.Field<string>(nameof(FeatureSampleMarker.Message)); Code = clip.Field<int>(nameof(FeatureSampleMarker.EventCode)); }
    }

    /// <summary>按发起窗口当前的播放头重新采样，不记录播放历史；倒拖和直接跳到同一时刻得到相同的标记列表。</summary>
    public sealed class SamplePresenter
    {
        /// <summary>读取显示快照的回调。</summary>
        private readonly Func<SequenceViewSnapshot> capture;
        /// <summary>用读取显示快照的回调初始化 SamplePresenter。</summary>
        public SamplePresenter(Func<SequenceViewSnapshot> capture)
        {
            this.capture = capture ?? throw new ArgumentNullException(nameof(capture));
        }
        /// <summary>记录当前内容供稍后读取或还原。</summary>
        public SampleState Capture()
        {
            var sequenceState = capture(); var currentTime = sequenceState.Time;
            var clips = sequenceState.Type == typeof(SampleSequence) ? sequenceState.Clips : Array.Empty<SequenceNodeSnapshot>();
            // 区间不含结束时刻，首尾相接时只显示后一段；点标记在命中时刻就进入列表。
            return new SampleState(sequenceState,
                clips.Where(c => c.Type == typeof(FeatureSampleInterval) && c.Field<bool>(nameof(FeatureSampleInterval.ShowInPreview)) && currentTime >= c.Start && currentTime < c.End)
                    .Select(c => new SampleIntervalState(c, currentTime)).ToArray(),
                clips.Where(c => c.Type == typeof(FeatureSampleLoop) && currentTime >= c.Start && currentTime < c.End)
                    .Select(c => new SampleLoopState(c, currentTime)).ToArray(),
                clips.Where(c => c.Type == typeof(FeatureSampleMarker) && c.Start <= currentTime).OrderBy(c => c.Start)
                    .Select(c => new SampleMarkerState(c)).ToArray());
        }
    }
}
