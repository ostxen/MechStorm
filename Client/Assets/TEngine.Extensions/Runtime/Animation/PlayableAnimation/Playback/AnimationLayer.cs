using System;
using System.Collections.Generic;
using UnityEngine;

namespace TEngine.Extensions.PlayableAnimation
{
    /// <summary>同层复用播放实例，跨层只共享 Clip 和默认配置。</summary>
    public sealed class AnimationLayer
    {
        private readonly PlayableAnimationController _owner;
        private readonly AnimationLayerMixerNode _root;
        private readonly Dictionary<AnimationId, AnimationStateHandle> _states = new Dictionary<AnimationId, AnimationStateHandle>();
        /// <summary>直引资源不占用注册 ID，也不申请额外租约。</summary>
        private Dictionary<object, AnimationStateHandle> _direct;
        private AvatarMask _mask;
        private bool _additive;
        private float _targetWeight, _remaining;

        internal AnimationLayer(PlayableAnimationController owner, AnimationLayerMixerNode root, AnimationMixerNode mixer, int index)
        {
            _owner = owner;
            _root = root;
            Mixer = mixer;
            Index = index;
        }

        public int Index { get; }
        public AnimationMixerNode Mixer { get; }
        public IReadOnlyDictionary<AnimationId, AnimationStateHandle> States => _states;
        public AnimationStateHandle CurrentState => (Mixer.CurrentNode as AnimationClipNode)?.StateHandle;
        private AnimationBlendTreeHandle _tree;
        public AnimationBlendTreeHandle CurrentBlendTree => Mixer.CurrentNode == null ? null : _tree;
        public AnimationId? CurrentId => CurrentState is { } state && state.Id.IsValid ? state.Id : CurrentBlendTree?.Id;

        public AvatarMask Mask
        {
            get => _mask;
            set { _root.SetLayerMask(Index, value); _mask = value; }
        }

        public bool IsAdditive
        {
            get => _additive;
            set { _root.SetLayerAdditive(Index, value); _additive = value; }
        }

        public float Weight
        {
            get => _root.GetLayerWeight(Index);
            set { _root.SetLayerWeight(Index, value); CancelFade(); }
        }

        public float TargetWeight => _remaining > 0f ? _targetWeight : Weight;
        public float RemainingFadeDuration => _remaining;

        /// <summary>仅改变本层的输出贡献，权重归零不停止状态或清除监听。</summary>
        public void StartFade(float targetWeight, float duration)
        {
            if (!(targetWeight >= 0f && targetWeight <= 1f)) throw new ArgumentOutOfRangeException(nameof(targetWeight));
            if (!(duration >= 0f && duration < float.PositiveInfinity)) throw new ArgumentOutOfRangeException(nameof(duration));
            if (duration == 0f || Weight == targetWeight) { Weight = targetWeight; return; }
            if (_remaining > 0f && _targetWeight == targetWeight && duration >= _remaining) return;
            _targetWeight = targetWeight;
            _remaining = duration;
        }

        internal void CancelFade() => _remaining = 0f;

        internal void UpdateFade(float deltaTime)
        {
            if (_remaining <= 0f || deltaTime <= 0f) return;
            if (deltaTime >= _remaining) { Weight = _targetWeight; return; }
            _root.SetLayerWeight(Index, Mathf.Lerp(Weight, _targetWeight, deltaTime / _remaining));
            _remaining -= deltaTime;
        }

        public bool TryGetState(AnimationId key, out AnimationStateHandle state) => _states.TryGetValue(key, out state);

        public AnimationStateHandle GetState(AnimationId key)
        {
            if (TryGetState(key, out var state)) return state;
            if (Mixer.IsDisposed) throw new ObjectDisposedException(nameof(AnimationLayer));
            var binding = _owner.GetBinding(key);
            state = CreateState(key, binding.Clip, binding.Defaults);
            _states.Add(key, state);
            return state;
        }

        private AnimationStateHandle CreateState(AnimationId key, AnimationClip clip, AnimationPlaybackDefaults defaults)
        {
            var node = new AnimationClipNode(_owner.Graph.Graph, clip, defaults.WrapMode, defaults.RestartOnPlay)
            {
                Id = key, EventQueue = _owner.EventQueue, Speed = defaults.Speed
            };
            Mixer.AddChild(node);
            var state = new AnimationStateHandle(key, Index, node, Mixer, defaults);
            node.StateHandle = state;
            return state;
        }

        public bool Play(string id, float? fadeDuration = null) => Play(new AnimationId(id), fadeDuration);

        public bool Play(AnimationClip clip, float? fadeDuration = null)
        {
            if (!clip || clip.legacy) throw new ArgumentException("需要非 Legacy AnimationClip。", nameof(clip));
            return PlayDirect(clip, null, fadeDuration);
        }

        public bool Play(AnimationClipConfig transition, float? fadeDuration = null)
        {
            if (transition == null) throw new ArgumentNullException(nameof(transition));
            return _owner.IsRegistered(transition) ? Play(transition.Id, fadeDuration) : PlayDirect(transition, transition, fadeDuration);
        }

        private bool PlayDirect(object identity, AnimationClipConfig transition, float? fadeDuration)
        {
            if (Mixer.IsDisposed) throw new ObjectDisposedException(nameof(AnimationLayer));
            var request = new AnimationPlaybackOptions { FadeDuration = fadeDuration };
            ValidateParameters(request);
            _direct ??= new Dictionary<object, AnimationStateHandle>();
            if (!_direct.TryGetValue(identity, out var state))
            {
                var error = transition?.ValidationError();
                if (error != null) throw new ArgumentException(error, nameof(transition));
                var clip = transition?.Clip ?? (AnimationClip)identity;
                var defaults = transition?.Defaults ?? AnimationClipConfig.ClipDefaults(clip);
                state = CreateState(default, clip, defaults);
                _direct.Add(identity, state);
            }
            return PlayState(state, request);
        }

        public bool Play(AnimationStateHandle state, float? fadeDuration = null)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (!state.IsValid) throw new ObjectDisposedException(nameof(AnimationStateHandle));
            if (!state.BelongsTo(Mixer)) throw new ArgumentException("状态不属于当前播放器的此层。", nameof(state));
            var request = new AnimationPlaybackOptions(state.Id) { FadeDuration = fadeDuration };
            ValidateParameters(request);
            return PlayState(state, request);
        }

        public bool Play(AnimationId key, float? fadeDuration = null)
        {
            if (!_owner.TryGetBlendTree(key, out var tree))
                return Play(new AnimationPlaybackOptions(key) { FadeDuration = fadeDuration });
            if (tree.Layer != Index) return false;
            if (!fadeDuration.HasValue || !AnimationPlaybackDefaults.ValidFade(fadeDuration.Value, AnimationFadeCurve.Linear))
                throw new ArgumentException($"混合树 {key} 需要有限的非负过渡时长。", nameof(fadeDuration));
            Mixer.CrossFade(tree.Node.InputPort, fadeDuration.Value);
            _tree = tree;
            _owner.Graph.Play();
            return true;
        }

        public bool Play(AnimationPlaybackOptions request)
        {
            var key = request.Id;
            if (!_owner.HasClip(key))
            {
                if (_owner.TryGetBlendTree(key, out _)) throw new NotSupportedException("混合树请使用 Play(key, fadeDuration)。");
                return false;
            }
            ValidateParameters(request);
            return PlayState(GetState(key), request);
        }

        private static void ValidateParameters(AnimationPlaybackOptions request)
        {
            if (!request.ValidParameters) throw new InvalidOperationException($"AnimationPlaybackOptions 无效：{request.Id}");
        }

        private bool PlayState(AnimationStateHandle state, AnimationPlaybackOptions request)
        {
            var fade = state.Defaults.ResolveFade(CurrentId, request);
            var restart = request.ApplyTo(state);
            Mixer.CrossFade(state.Node.InputPort, fade.Duration, fade.Curve, restart);
            _tree = null;
            _owner.Graph.Play();
            return true;
        }

        public void Stop()
        {
            CancelFade();
            _tree = null;
            Mixer.Stop();
        }

        internal void ClearBindings()
        {
            CancelFade();
            _tree = null;
            Mixer.ClearChildren();
            _states.Clear();
            _direct?.Clear();
        }
    }
}
