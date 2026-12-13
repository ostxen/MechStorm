using System;
using System.Collections.Generic;
using UnityEngine.Playables;

namespace TEngine.Extensions.PlayableAnimation
{
    /// <summary>
    /// 记录采集时的 Graph、状态、事件队列和资源数量，供调试界面与故障记录读取。
    /// </summary>
    public sealed class AnimationSnapshot
    {
        internal AnimationSnapshot(
            string graphName,
            DirectorUpdateMode updateMode,
            bool graphPlaying,
            bool graphDisposed,
            int playableRootCount,
            int stateCount,
            int leaseCount,
            int queuedEventCount,
            IReadOnlyList<AnimationStateSnapshot> states,
            IReadOnlyList<AnimationBlendTreeSnapshot> blendTrees)
        {
            GraphName = graphName;
            UpdateMode = updateMode;
            GraphPlaying = graphPlaying;
            GraphDisposed = graphDisposed;
            PlayableRootCount = playableRootCount;
            StateCount = stateCount;
            LeaseCount = leaseCount;
            QueuedEventCount = queuedEventCount;
            States = states;
            BlendTrees = blendTrees;
            CapturedAtUtcTicks = DateTime.UtcNow.Ticks;
        }

        public string GraphName { get; }

        public DirectorUpdateMode UpdateMode { get; }

        public bool GraphPlaying { get; }

        public bool GraphDisposed { get; }

        public int PlayableRootCount { get; }

        public int StateCount { get; }

        public int LeaseCount { get; }

        public int QueuedEventCount { get; }

        public long CapturedAtUtcTicks { get; }

        public IReadOnlyList<AnimationStateSnapshot> States { get; }

        public IReadOnlyList<AnimationBlendTreeSnapshot> BlendTrees { get; }

        public int BlendTreeCount => BlendTrees.Count;
    }

    public readonly struct AnimationBlendTreeSnapshot
    {
        internal AnimationBlendTreeSnapshot(AnimationBlendTreeHandle tree)
        {
            Id = tree.Id;
            Layer = tree.Layer;
            Weight = tree.Weight;
            PlaybackState = tree.PlaybackState;
        }

        public AnimationId Id { get; }
        public int Layer { get; }
        public float Weight { get; }
        public AnimationPlaybackState PlaybackState { get; }
    }

    public readonly struct AnimationStateSnapshot
    {
        internal AnimationStateSnapshot(AnimationStateHandle state)
        {
            var clip = state.Node.Clip;
            DisplayName = state.Id.IsValid ? state.Id.Value : clip.name;
            float time = state.Time;
            bool loop = state.Node.WrapMode == UnityEngine.WrapMode.Loop;
            if (loop && clip.length > 0f) time = UnityEngine.Mathf.Repeat(time, clip.length);
            TotalFrames = UnityEngine.Mathf.RoundToInt(clip.length * clip.frameRate);
            Frame = UnityEngine.Mathf.Min(TotalFrames, UnityEngine.Mathf.FloorToInt(time * clip.frameRate));
            PlayVersion = state.PlayVersion;
            IsCurrent = state.IsCurrent;
            TargetWeight = state.TargetWeight;
            RemainingFadeDuration = state.RemainingFadeDuration;
            LastMarker = state.LastMarker;
            NextMarker = null;
            var markers = state.Node.EventDispatcher.Markers;
            foreach (var marker in markers)
            {
                if (marker.Time <= 0f || marker.Time > clip.length) continue;
                if (marker.Time > time) { NextMarker = marker; break; }
                if (loop && NextMarker == null) NextMarker = marker;
            }
            Id = state.Id;
            Layer = state.Layer;
            Length = state.Length;
            Time = state.Time;
            NormalizedTime = state.NormalizedTime;
            Speed = state.Speed;
            Weight = state.Weight;
            IsPlaying = state.IsPlaying;
            IsComplete = state.IsComplete;
            PlaybackState = state.PlaybackState;
        }

        public AnimationId Id { get; }

        public int Layer { get; }

        public float Length { get; }

        public float Time { get; }

        public float NormalizedTime { get; }
        /// <summary>片段内从零计的采样帧。</summary>
        public int Frame { get; }
        /// <summary>原片段终点帧。</summary>
        public int TotalFrames { get; }
        /// <summary>采样时的播放代次。</summary>
        public int PlayVersion { get; }
        /// <summary>当前层选中的目标。</summary>
        public bool IsCurrent { get; }
        /// <summary>混合结束时的目标权重。</summary>
        public float TargetWeight { get; }
        /// <summary>剩余过渡秒数。</summary>
        public float RemainingFadeDuration { get; }
        /// <summary>按正向播放顺序查找的下一配置点。</summary>
        public AnimationEventMarker NextMarker { get; }
        /// <summary>主动记录的最近派发点。</summary>
        public AnimationEventMarker LastMarker { get; }

        public string DisplayName { get; }

        /// <summary>仅监控请求时格式化，不在动画更新中构造文本。</summary>
        internal string MonitorLabel() => $"{DisplayName} L{Layer} v{PlayVersion} {PlaybackState} F{Frame}/{TotalFrames}" +
            $" W{Weight:F2}->{TargetWeight:F2} {RemainingFadeDuration:F2}s" +
            (NextMarker == null ? "" : $" Next:{NextMarker.Id}@{NextMarker.Time:F3}") +
            (LastMarker == null ? "" : $" Last:{LastMarker.Id}");

        public float Speed { get; }

        public float Weight { get; }

        public bool IsPlaying { get; }

        public bool IsComplete { get; }

        public AnimationPlaybackState PlaybackState { get; }
    }
}
