using System;
using UnityEngine;

namespace TEngine.Extensions.UGUI.Feedback
{
    /// <summary>全局和局部配置共用的有序音效规则。</summary>
    [Serializable]
    public struct UIAudioRule
    {
        /// <summary>触发事件。</summary>
        public UIAudioCue cue;
        /// <summary>可匹配的设备集合。</summary>
        public UIAudioDevice devices;
        /// <summary>未填音效不遮挡后续规则。</summary>
        public AudioClip clip;

        /// <summary>按数组顺序选择首条有效规则，不区分掩码精确度。</summary>
        internal static bool TryGetClip(UIAudioRule[] rules, UIAudioCue cue, UIAudioDevice device, out AudioClip clip)
        {
            if (rules != null)
            {
                foreach (var rule in rules)
                {
                    if (rule.cue != cue || (rule.devices & device) == 0 || !rule.clip) continue;
                    clip = rule.clip;
                    return true;
                }
            }
            clip = null;
            return false;
        }
    }

    /// <summary>最近绑定的有效配置为所有控件提供默认音效。</summary>
    [CreateAssetMenu(menuName = "TEngine Extensions/UI Audio Profile", fileName = "UIAudioProfile")]
    public sealed class UIAudioProfile : ScriptableObject
    {
        /// <summary>从上到下匹配。</summary>
        [SerializeField] private UIAudioRule[] rules;
        /// <summary>运行时也可直接设置规则。</summary>
        public UIAudioRule[] Rules { get => rules; set => rules = value; }
        /// <summary>按设备和事件选择音效。</summary>
        public bool TryGetClip(UIAudioCue cue, UIAudioDevice device, out AudioClip clip) => UIAudioRule.TryGetClip(rules, cue, device, out clip);
    }
}
