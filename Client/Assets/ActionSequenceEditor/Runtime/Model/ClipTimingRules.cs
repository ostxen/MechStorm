using System;
using ActionSequenceEditor.Model;
using UnityEngine;

namespace ActionSequenceEditor
{
    /// <summary>片段时间和混合边界的领域规则，供属性编辑与交互共用。</summary>
    public static class ClipTimingRules
    {
        /// <summary>允许的最短区间片段时长（秒）。</summary>
        public const float MinimumLength = .01f;
        /// <summary>校验目标片段的起始和时长约束。</summary>
        public static void RequireTiming(ActionClip clip, float start, float length)
        {
            if (!Finite(start) || !Finite(length) || !Finite(start + length) || start < 0 || length < 0)
                throw new ArgumentOutOfRangeException(nameof(start), "片段时间必须为有限非负值。");
            if (clip.CanScale() && length < MinimumLength)
                throw new ArgumentOutOfRangeException(nameof(length), "片段最短为0.01秒。");
        }
        /// <summary>将已确定的起始时间和时长写回片段。</summary>
        public static void ApplyTiming(ActionClip clip, float start, float length)
        {
            RequireTiming(clip, start, length);
            clip.StartTime = start;
            if (clip.CanScale())
            {
                var previousLength = clip.Length;
                clip.Length = length;
                if (clip.Length < previousLength) clip.ConstrainAuthoredBlends();
            }
        }
        /// <summary>属性输入先吸附再求可行区间；最短长度不能突破相邻片段边界。</summary>
        public static void ApplyPropertyTiming(ActionClip clip, float start, float end, float snapInterval)
        {
            if (!Finite(start) || !Finite(end) || !Finite(snapInterval) || snapInterval <= 0) throw new ArgumentOutOfRangeException(nameof(start));
            var next = clip.GetNextSibling();
            var bounds = NeighborBounds(clip, clip.GetPreviousSibling(), next, true);
            var minimum = Math.Max(0, bounds.x);
            var maximum = next == null ? float.PositiveInfinity : bounds.y;
            var minimumLength = clip.CanScale() ? MinimumLength : 0;
            if (maximum - minimum < minimumLength) throw new InvalidOperationException("相邻片段之间没有满足最短长度的空间。");
            start = (float)(Math.Round((double)start / snapInterval, MidpointRounding.ToEven) * snapInterval);
            end = (float)(Math.Round((double)end / snapInterval, MidpointRounding.ToEven) * snapInterval);
            start = Math.Max(minimum, Math.Min(Math.Min(start, end), maximum - minimumLength));
            end = Math.Min(maximum, Math.Max(start + minimumLength, end));
            if (!Finite(start) || !Finite(end)) throw new ArgumentOutOfRangeException(nameof(start));
            // 点事件只移动起点，不能通过EndTime改写其保留的原始长度字段。
            ApplyTiming(clip, start, clip.CanScale() ? Math.Max(MinimumLength, end - start) : 0);
        }

        /// <summary>混合参数不能侵占另一个方向已使用的片段时长。</summary>
        public static void ApplyPropertyBlend(ActionClip clip, bool isBlendIn, float duration)
        {
            if (!Finite(duration)) throw new ArgumentOutOfRangeException(nameof(duration));
            if (isBlendIn ? !clip.CanBlendIn() : !clip.CanBlendOut()) throw new InvalidOperationException("片段不支持此混合方向。");
            duration = Math.Max(0, Math.Min(duration, clip.Length - (isBlendIn ? clip.BlendOut : clip.BlendIn)));
            if (isBlendIn) clip.BlendIn = duration; else clip.BlendOut = duration;
        }

        /// <summary>判断输入是否为有限数值。</summary>
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        /// <summary>属性允许相邻片段半长交叠；边缘拖动使用严格边界。</summary>
        public static Vector2 NeighborBounds(ActionClip clip, IDirectable previous, IDirectable next, bool allowCrossBlend)
        {
            var minimum = previous?.EndTime ?? clip.Parent?.StartTime ?? 0;
            var maximum = next?.StartTime ?? clip.Parent?.EndTime ?? float.PositiveInfinity;
            if (allowCrossBlend && clip.CanCrossBlend(previous))
                minimum -= Mathf.Min(clip.Length / 2, (previous.EndTime - previous.StartTime) / 2);
            if (allowCrossBlend && clip.CanCrossBlend(next))
                maximum += Mathf.Min(clip.Length / 2, (next.EndTime - next.StartTime) / 2);
            return new Vector2(minimum, maximum);
        }
    }
}
