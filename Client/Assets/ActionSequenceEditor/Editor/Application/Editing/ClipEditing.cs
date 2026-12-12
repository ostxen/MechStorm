using System;
using System.Collections.Generic;
using System.Linq;
using ActionSequenceEditor.Model;

namespace ActionSequenceEditor.Application
{
    /// <summary>片段时间应用用例只接收作者候选，不解释像素、捕获或吸附。</summary>
    public sealed class ClipEditing
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SequenceSession session;
        /// <summary>用当前编辑的序列会话初始化 ClipEditing。</summary>
        public ClipEditing(SequenceSession session) { this.session = session ?? throw new ArgumentNullException(nameof(session)); }

        /// <summary>属性提交独占一次作者事务，不参与其他窗口尚未结束的手势。</summary>
        public void SetTiming(ActionClip clip, float start, float end, float snapInterval)
        {
            RequirePropertyEdit(clip);
            session.Edit("Edit clip timing", () => ClipTimingRules.ApplyPropertyTiming(clip, start, end, snapInterval));
        }
        /// <summary>精确匹配源时长，不能覆盖相邻片段。</summary>
        public bool MatchSourceLength(ActionClip clip, float length)
        {
            RequirePropertyEdit(clip);
            if (clip is PointClip || !clip.CanScale() || !float.IsFinite(length) || length <= 0 ||
                !clip.FitsSiblingTiming(clip.StartTime, clip.StartTime + length)) return false;
            session.Edit("Match source length", () => ClipTimingRules.ApplyTiming(clip, clip.StartTime, length));
            return true;
        }
        /// <summary>修改片段淡入淡出的时长。</summary>
        public void SetBlend(ActionClip clip, bool isBlendIn, float duration)
        {
            RequirePropertyEdit(clip);
            session.Edit("Edit clip blend", () => ClipTimingRules.ApplyPropertyBlend(clip, isBlendIn, duration));
        }
        /// <summary>拒绝不能进行属性编辑的片段。</summary>
        private void RequirePropertyEdit(ActionClip clip)
        {
            RequireClip(clip);
            if (session.IsEditing) throw new InvalidOperationException("请先完成当前编辑。");
        }

        /// <summary>一次候选中的片段必须仍属于当前图，全部重验后才一起更新。</summary>
        public void Move(SequenceEditTransaction token, IReadOnlyDictionary<ActionClip, float> originalStartTimes, float timeOffset)
        {
            RequireToken(token);
            if (originalStartTimes == null || originalStartTimes.Count == 0) throw new ArgumentException("没有移动片段。");
            RequireFinite(timeOffset);
            foreach (var pair in originalStartTimes) { RequireClip(pair.Key); RequireFinite(pair.Value); }
            timeOffset = Math.Max(timeOffset, -originalStartTimes.Values.Min());
            var appliedOffset = timeOffset;
            foreach (var pair in originalStartTimes) ClipTimingRules.RequireTiming(pair.Key, pair.Value + appliedOffset, pair.Key.Length);
            token.Update(() => { foreach (var pair in originalStartTimes) ClipTimingRules.ApplyTiming(pair.Key, pair.Value + appliedOffset, pair.Key.Length); });
        }
        /// <summary>在手势事务中更新指定片段的起点和时长。</summary>
        public void Resize(SequenceEditTransaction token, ActionClip clip, float start, float length)
        {
            RequireToken(token); RequireClip(clip); RequireFinite(start); RequireFinite(length);
            if (!clip.CanScale()) throw new InvalidOperationException("片段不支持缩放。");
            ClipTimingRules.RequireTiming(clip, start, length);
            token.Update(() => ClipTimingRules.ApplyTiming(clip, start, length));
        }
        /// <summary>手势可暂时显示重叠候选；结束时整批验收，不在View复制合法性规则。</summary>
        public bool Finish(SequenceEditTransaction token, IEnumerable<ActionClip> candidates)
        {
            RequireToken(token);
            try
            {
                foreach (var clip in candidates)
                {
                    RequireClip(clip);
                    ClipTimingRules.RequireTiming(clip, clip.StartTime, clip.Length);
                    if (!clip.FitsSiblingTiming()) { token.Cancel(); return false; }
                }
                token.Commit("Drag timeline clips");
                return true;
            }
            catch { if (token.IsActive) token.Cancel(); throw; }
        }
        /// <summary>将片段时长对齐到循环边界。</summary>
        public void MatchLoopLength(ActionClip clip, int loopStep)
        {
            RequirePropertyEdit(clip);
            if (clip is not ISubClipContainable loop || loop.SubClipLength <= 0 || loop.SubClipSpeed <= 0)
                throw new InvalidOperationException("片段没有有效的源循环。");
            var length = loopStep < 0 ? loop.GetPreviousLoopAlignedLength()
                : loopStep > 0 ? loop.GetNextLoopAlignedLength() : loop.SubClipLength / loop.SubClipSpeed;
            ClipTimingRules.RequireTiming(clip, clip.StartTime, length);
            var next = clip.GetNextSibling();
            if (loopStep > 0 && next != null && clip.StartTime + length > next.StartTime) return;
            if (!clip.FitsSiblingTiming(clip.StartTime, clip.StartTime + length))
                throw new InvalidOperationException("目标时长超出相邻片段边界。");
            session.Edit("Match clip loop", () => ClipTimingRules.ApplyTiming(clip, clip.StartTime, length));
        }
        /// <summary>确认操作属于当前编辑事务。</summary>
        private void RequireToken(SequenceEditTransaction token)
        { if (!session.Owns(token)) throw new InvalidOperationException("编辑令牌已失效或不属于此会话。"); }
        /// <summary>确认片段可以参与此次编辑。</summary>
        private void RequireClip(ActionClip clip)
        {
            if (clip == null || session.Sequence == null || !session.Sequence.directables.Contains(clip) || clip.IsLocked)
                throw new InvalidOperationException("片段已失效或锁定。");
        }
        /// <summary>拒绝不是有限数的输入。</summary>
        private static void RequireFinite(float value)
        { if (float.IsNaN(value) || float.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value)); }
    }
}
