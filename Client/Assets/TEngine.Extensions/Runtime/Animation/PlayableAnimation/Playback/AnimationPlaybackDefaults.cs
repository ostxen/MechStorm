using System;
using UnityEngine;

namespace TEngine.Extensions.PlayableAnimation
{
    /// <summary>只匹配发起播放的层上的当前动作，来源可以由其他库挂载。</summary>
    [Serializable]
    public struct AnimationTransitionRule
    {
        [SerializeField] private string _fromId;
        public AnimationId FromId { get => new(_fromId); set => _fromId = value.Value; }
        public float FadeDuration;
        public AnimationFadeCurve FadeCurve;
    }

    /// <summary>库与异步目录共用的目标配置。未填写的结构体不能用于绑定。</summary>
    [Serializable]
    public struct AnimationPlaybackDefaults
    {
        public WrapMode WrapMode;
        public float Speed;
        public bool RestartOnPlay;
        public float FadeDuration;
        public AnimationFadeCurve FadeCurve;
        public AnimationTransitionRule[] TransitionRules;

        /// <summary>逐字段覆盖，显式零时长与未指定有不同语义。</summary>
        public (float Duration, AnimationFadeCurve Curve) ResolveFade(AnimationId? fromId, AnimationPlaybackOptions request = default)
        {
            if (fromId != null && TransitionRules != null)
            {
                foreach (var rule in TransitionRules)
                    if (rule.FromId == fromId)
                        return (request.FadeDuration ?? rule.FadeDuration, request.FadeCurve ?? rule.FadeCurve);
            }
            return (request.FadeDuration ?? FadeDuration, request.FadeCurve ?? FadeCurve);
        }

        internal static bool ValidFade(float duration, AnimationFadeCurve curve) =>
            duration >= 0f && duration < float.PositiveInfinity &&
            (curve == AnimationFadeCurve.Linear || curve == AnimationFadeCurve.SmoothStep);

        /// <summary>在生成节点前检查配置，编辑器与运行时报告同一原因。</summary>
        public string ValidationError(AnimationId key) => !key.IsValid ? "缺少 Id" : ValidationError();

        public string ValidationError()
        {
            if (!AnimationClipNode.IsSupportedWrapMode(WrapMode)) return "WrapMode 必须为 Once 或 Loop";
            if (!(Speed > 0f && Speed < float.PositiveInfinity)) return "Speed 必须为有限正数";
            if (!ValidFade(FadeDuration, FadeCurve)) return "默认 FadeDuration 或 FadeCurve 无效";
            if (TransitionRules == null) return null;
            for (int i = 0; i < TransitionRules.Length; i++)
            {
                var rule = TransitionRules[i];
                if (!rule.FromId.IsValid) return $"TransitionRules[{i}] 缺少 FromId";
                if (!ValidFade(rule.FadeDuration, rule.FadeCurve)) return $"来源 {rule.FromId} 的时长或曲线无效";
                for (int j = 0; j < i; j++)
                    if (TransitionRules[j].FromId == rule.FromId) return $"来源 {rule.FromId} 重复";
            }
            return null;
        }
    }
}
