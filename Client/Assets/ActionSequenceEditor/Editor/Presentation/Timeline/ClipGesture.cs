using System;
using System.Collections.Generic;
using System.Linq;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Model;

namespace ActionSequenceEditor.Presentation.Timeline
{
    /// <summary>处理时间轴上片段的拖动和边缘缩放。</summary>
    public sealed class ClipGesture
    {
        /// <summary>用于申请和结束拖动事务的文档会话。</summary>
        private readonly SequenceSession session;
        /// <summary>在拖动事务中修改片段时序的入口。</summary>
        private readonly ClipEditing editing;
        /// <summary>拖动开始时各片段的起始时间（秒）。</summary>
        private readonly Dictionary<ActionClip, float> originalStartTimes = new Dictionary<ActionClip, float>();
        /// <summary>当前尚未完成的编辑事务。</summary>
        private SequenceEditTransaction transaction;
        /// <summary>用户按下时命中的片段。</summary>
        private ActionClip primaryClip;
        /// <summary>按下时的片段时长（秒）和指针横坐标（像素）。</summary>
        private float originalLength, downX;
        /// <summary>负值调整左边缘，正值调整右边缘，零表示移动。</summary>
        private int edge;
        /// <summary>可吸附的时间点，不含正在拖动的片段。</summary>
        private float[] snapReferenceTimes = Array.Empty<float>();
        /// <summary>指针是否已离开按下位置。</summary>
        private bool moved;
        /// <summary>显示本次拖动涉及的起止参考线。</summary>
        public ClipGuideState[] Guides => !Active || !moved ? Array.Empty<ClipGuideState>() : new[]
        {
            Guide(originalStartTimes.Keys.Min(clip => clip.StartTime), edge <= 0),
            Guide(originalStartTimes.Keys.Max(clip => clip.EndTime), edge >= 0)
        };
        /// <summary>判断参考线是否与吸附点重合。</summary>
        private ClipGuideState Guide(float time, bool visible) => new ClipGuideState(time, snapReferenceTimes.Any(reference => Math.Abs(reference - time) < .00001f), visible);
        /// <summary>此次拖动是否仍持有编辑事务。</summary>
        public bool Active => transaction?.IsActive == true;
        /// <summary>绑定拖动所用的编辑会话和片段操作。</summary>
        public ClipGesture(SequenceSession session, ClipEditing editing) { this.session = session; this.editing = editing; }
        /// <summary>记录按下时的片段位置和吸附点；已有编辑占用会话时返回 false。</summary>
        public bool Begin(object owner, ActionClip target, IEnumerable<ActionClip> selected, int resizeEdge, float x, float playhead)
        {
            transaction = session.BeginEdit(owner);
            if (transaction == null) return false;
            primaryClip = target; edge = resizeEdge; downX = x; originalLength = target.Length;
            originalStartTimes.Clear();
            foreach (var clip in selected.Where(clip => !clip.IsLocked)) originalStartTimes[clip] = clip.StartTime;
            if (!originalStartTimes.ContainsKey(primaryClip)) originalStartTimes.Add(primaryClip, primaryClip.StartTime);
            snapReferenceTimes = session.Sequence.AllTracks.SelectMany(track => track.Clips).Where(clip => !originalStartTimes.ContainsKey(clip))
                .SelectMany(clip => new[] { clip.StartTime, clip.EndTime }).Concat(new[] { 0f, session.Sequence.Length, playhead }).Distinct().ToArray();
            return true;
        }
        /// <summary>按相对按下位置的位移移动选中片段，或调整主片段的一侧边界。</summary>
        public void Move(float x, bool shift, TimeTransform transform, EditorSettings settings)
        {
            if (!Active) return;
            moved |= x != downX;
            var delta = transform.Duration(x - downX);
            var originalStartTime = originalStartTimes[primaryClip];
            if (edge == 0)
            {
                var candidate = Snap(originalStartTime + delta, originalLength, shift, transform.Span, settings);
                editing.Move(transaction, originalStartTimes, candidate - originalStartTime);
            }
            else if (edge < 0)
            {
                var end = originalStartTime + originalLength;
                var start = Math.Max(0, Math.Min(end - ClipTimingRules.MinimumLength, Snap(originalStartTime + delta, 0, shift, transform.Span, settings)));
                editing.Resize(transaction, primaryClip, start, Math.Max(ClipTimingRules.MinimumLength, end - start));
            }
            else
            {
                var end = Math.Max(originalStartTime + ClipTimingRules.MinimumLength, Snap(originalStartTime + originalLength + delta, 0, shift, transform.Span, settings));
                editing.Resize(transaction, primaryClip, originalStartTime, Math.Max(ClipTimingRules.MinimumLength, end - originalStartTime));
            }
        }
        /// <summary>将候选时间吸附到网格；按住 Shift 时跳过邻近边界吸附。</summary>
        private float Snap(float value, float duration, bool shift, float span, EditorSettings settings)
        {
            if (!settings.MagnetSnapping) return value;
            value = (float)Math.Round(value / settings.TimeStep, MidpointRounding.ToEven) * settings.TimeStep;
            if (shift) return value;
            var snapThreshold = span * .01f; var result = value;
            foreach (var reference in snapReferenceTimes)
            {
                var startDistance = Math.Abs(reference - value); var endDistance = Math.Abs(reference - value - duration);
                if (startDistance < snapThreshold) { snapThreshold = startDistance; result = reference; }
                if (endDistance < snapThreshold) { snapThreshold = endDistance; result = reference - duration; }
            }
            return result;
        }
        /// <summary>结束拖动并提交本次片段编辑。</summary>
        public void Finish()
        {
            var current = transaction;
            var candidates = originalStartTimes.Keys.ToArray();
            Clear();
            if (current?.IsActive == true) editing.Finish(current, candidates);
        }
        /// <summary>取消拖动并还原按下时的片段状态。</summary>
        public void Cancel() { var current = transaction; Clear(); current?.Cancel(); }
        /// <summary>清除本次交互留下的状态。</summary>
        private void Clear() { transaction = null; primaryClip = null; originalStartTimes.Clear(); snapReferenceTimes = Array.Empty<float>(); moved = false; }
    }
}
