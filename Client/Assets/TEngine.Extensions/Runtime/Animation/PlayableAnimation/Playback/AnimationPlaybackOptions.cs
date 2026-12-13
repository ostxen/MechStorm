using System;
using UnityEngine;

namespace TEngine.Extensions.PlayableAnimation
{
    /// <summary>只覆盖本次 Clip 播放，null 表示未指定。</summary>
    public struct AnimationPlaybackOptions
    {
        public AnimationId Id { get; }
        public float? FadeDuration { get; set; }
        public AnimationFadeCurve? FadeCurve { get; set; }
        public float? Speed { get; set; }
        public WrapMode? WrapMode { get; set; }
        public bool? RestartOnPlay { get; set; }
        public float? NormalizedStartTime { get; set; }

        public AnimationPlaybackOptions(AnimationId animationId) : this() => Id = animationId;

        public bool IsValid => Id.IsValid && ValidParameters;

        internal bool ValidParameters =>
            AnimationPlaybackDefaults.ValidFade(FadeDuration.GetValueOrDefault(), FadeCurve.GetValueOrDefault()) &&
            (!Speed.HasValue || (Speed >= 0f && Speed < float.PositiveInfinity)) &&
            (!WrapMode.HasValue || AnimationClipNode.IsSupportedWrapMode(WrapMode.Value)) &&
            (!NormalizedStartTime.HasValue || (NormalizedStartTime >= 0f && NormalizedStartTime <= 1f));

        /// <summary>已结束的 Once 必须能重播；定位只在本次生效。</summary>
        internal bool ApplyTo(AnimationStateHandle state)
        {
            var node = state.Node;
            var restart = NormalizedStartTime.HasValue || (RestartOnPlay ?? state.Defaults.RestartOnPlay) ||
                          node.PlaybackState == AnimationPlaybackState.Completed;
            node.ConfigurePlayback(WrapMode ?? state.Defaults.WrapMode, restart);
            node.Speed = Speed ?? state.Defaults.Speed;
            node.PrepareForPlay(restart, node.Length * NormalizedStartTime.GetValueOrDefault());
            return restart;
        }
    }
}
