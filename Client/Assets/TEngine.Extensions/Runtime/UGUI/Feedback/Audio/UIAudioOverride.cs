using UnityEngine;

namespace TEngine.Extensions.UGUI.Feedback
{
    /// <summary>局部未命中时回退、仅用局部或完全静音。</summary>
    public enum UIAudioOverrideMode { Fallback, Exclusive, Silent }

    /// <summary>只覆盖当前对象，禁用时使用全局配置。</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("TEngine/UI/Audio Override")]
    public sealed class UIAudioOverride : MonoBehaviour
    {
        /// <summary>默认回退全局配置。</summary>
        [SerializeField] private UIAudioOverrideMode mode;
        /// <summary>本控件优先采用的规则。</summary>
        [SerializeField] private UIAudioRule[] rules;
        /// <summary>局部覆盖模式。</summary>
        public UIAudioOverrideMode Mode { get => mode; set => mode = value; }
        /// <summary>局部规则顺序与全局一致。</summary>
        public UIAudioRule[] Rules { get => rules; set => rules = value; }
        /// <summary>仅解析局部规则，是否回退由路由决定。</summary>
        public bool TryGetClip(UIAudioCue cue, UIAudioDevice device, out AudioClip clip) => UIAudioRule.TryGetClip(rules, cue, device, out clip);
    }
}
