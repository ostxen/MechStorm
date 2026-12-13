using System;

namespace TEngine.Extensions.PlayableAnimation
{
    /// <summary>
    /// 提供已绑定动画的时间、速度、权重和完成状态访问入口；有效期随所属 Controller 的绑定。
    /// </summary>
    public sealed class AnimationStateHandle
    {
        internal AnimationStateHandle(AnimationId key, int layer, AnimationClipNode node, AnimationMixerNode mixer, AnimationPlaybackDefaults defaults)
        {
            Defaults = defaults;
            Id = key;
            Layer = layer;
            Node = node;
            _mixer = mixer;
        }

        internal AnimationClipNode Node { get; }
        internal bool BelongsTo(AnimationMixerNode mixer) => ReferenceEquals(_mixer, mixer);
        public UnityEngine.AnimationClip Clip => ValidNode.Clip;
        internal AnimationPlaybackDefaults Defaults { get; }
        /// <summary>由所属层提供实时过渡信息，不复制过渡状态。</summary>
        private readonly AnimationMixerNode _mixer;
        /// <summary>仅监听本次播放，须在 Play 之后注册。</summary>
        public event Action<AnimationEventRecord> MarkerReached;
        /// <summary>本次自然结束，停止或替换不视为完成。</summary>
        public event Action<AnimationStateHandle> Completed;
        /// <summary>仅在主动开启诊断时保留最近一次派发的点。</summary>
        private bool _traceMarkers;
        /// <summary>关闭时立即丢弃历史。</summary>
        public bool TraceMarkers
        {
            get => _traceMarkers;
            set { _traceMarkers = value; if (!value) LastMarker = null; }
        }
        /// <summary>最近一次实际派发的标记，不包含失效记录。</summary>
        public AnimationEventMarker LastMarker { get; private set; }
        /// <summary>默认中断即停止派发，尾音等确需保留时显式开启。</summary>
        public bool RaiseEventsDuringFadeOut { get; set; }
        /// <summary>当前播放代次，重播或中断后旧记录失效。</summary>
        public int PlayVersion => ValidNode.PlayVersion;
        /// <summary>是否为所属层的当前目标。</summary>
        public bool IsCurrent => IsValid && _mixer.CurrentNode == Node;
        /// <summary>是否正在向目标权重过渡。</summary>
        public bool IsFadingIn => IsCurrent && _mixer.RemainingFadeDuration > 0f && Weight < 1f;
        /// <summary>当前节点是否为退出中的源动作。</summary>
        public bool IsFadingOut => IsValid && !IsCurrent && Weight > 0f && _mixer.RemainingFadeDuration > 0f;
        /// <summary>本次混合的目标权重。</summary>
        public float TargetWeight => IsCurrent ? 1f : IsFadingOut ? 0f : Weight;
        /// <summary>仅参与混合的节点返回剩余秒数。</summary>
        public float RemainingFadeDuration => IsFadingIn || IsFadingOut ? _mixer.RemainingFadeDuration : 0f;
        /// <summary>按当前速度恢复播放后剩余的秒数；循环或零速无有限终点。</summary>
        public float RemainingTime => IsComplete ? 0f : ValidNode.WrapMode == UnityEngine.WrapMode.Loop || Speed == 0f
            ? float.PositiveInfinity : (Length - Time) / Speed;

        /// <summary>配置跨播放保留，监听只属于本次播放。</summary>
        internal void ClearPlaybackListeners()
        {
            MarkerReached = null;
            Completed = null;
        }

        /// <summary>队列验证来源和代次后才触发。</summary>
        internal void NotifyMarker(AnimationEventRecord record)
        {
            if (TraceMarkers) LastMarker = record.Marker;
            MarkerReached?.Invoke(record);
        }

        /// <summary>先解除旧订阅，回调中可以安全重播并注册新监听。</summary>
        internal void NotifyCompleted()
        {
            var callback = Completed;
            ClearPlaybackListeners();
            callback?.Invoke(this);
        }

        public AnimationId Id { get; }

        public int Layer { get; }

        public bool IsValid => Node != null && !Node.IsDisposed;

        private AnimationClipNode ValidNode => IsValid
            ? Node
            : throw new ObjectDisposedException(nameof(AnimationStateHandle), "动画绑定已失效。");

        /// <summary>为本次绑定登记标记；重新绑定后需重新登记。</summary>
        public void AddMarker(AnimationEventMarker marker) => ValidNode.EventDispatcher.AddMarker(marker);

        public void ClearMarkers() => ValidNode.EventDispatcher.Clear();

        public float Length => ValidNode.Length;

        public float Time
        {
            get => ValidNode.Time;
            set => ValidNode.Time = value;
        }

        public float NormalizedTime
        {
            get => ValidNode.NormalizedTime;
            set => ValidNode.NormalizedTime = value;
        }

        public float Speed
        {
            get => ValidNode.Speed;
            set => ValidNode.Speed = value;
        }

        public float Weight => ValidNode.Weight;

        public bool IsPlaying => IsValid && Node.IsPlaying;

        public bool IsComplete => IsValid && Node.IsComplete;

        public AnimationPlaybackState PlaybackState =>
            !IsValid
                ? AnimationPlaybackState.Stopped
                : Node.PlaybackState;
    }
}
