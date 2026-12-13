using System;
using UnityEngine;

namespace TEngine.Extensions.PlayableAnimation
{
    /// <summary>单个动画及其播放参数。独立播放无需标识，注册时要求唯一标识。</summary>
    [Serializable]
    public sealed class AnimationClipConfig
    {
        [SerializeField, Tooltip("独立播放可留空，注册时必须唯一。")]
        private string _animationId;
        [SerializeField] private AnimationClip _clip;
        [SerializeField] private AnimationPlaybackDefaults _defaults = new()
        {
            WrapMode = WrapMode.Once, Speed = 1f, FadeDuration = .15f, RestartOnPlay = true
        };

        public AnimationId Id => new(_animationId);
        public AnimationClip Clip => _clip;
        public AnimationPlaybackDefaults Defaults => _defaults;

        public AnimationClipConfig() { }

        public AnimationClipConfig(AnimationClip clip) : this(clip, ClipDefaults(clip)) { }

        /// <summary>裸片段跟随导入循环设置，不强制重启正在播放的动作。</summary>
        internal static AnimationPlaybackDefaults ClipDefaults(AnimationClip clip) => new()
        {
            WrapMode = clip && clip.isLooping ? WrapMode.Loop : WrapMode.Once, Speed = 1f, FadeDuration = .15f
        };

        public AnimationClipConfig(AnimationClip clip, AnimationPlaybackDefaults defaults)
        {
            _clip = clip;
            _defaults = defaults;
        }

        public AnimationClipConfig(AnimationId id, AnimationClip clip, AnimationPlaybackDefaults defaults) : this(clip, defaults)
        {
            _animationId = id.Value;
        }

        /// <summary>注册和库校验不能把无标识的独立配置当作绑定。</summary>
        public string BindingError() => Id.IsValid ? ValidationError() : "缺少 Id";

        public string ValidationError() => _clip == null || _clip.legacy
            ? "需要非 Legacy AnimationClip" : _defaults.ValidationError();
    }
}
