using System;
using System.Collections.Generic;
using UnityEngine;

namespace TEngine.Extensions.UGUI.Feedback
{
    /// <summary>先检查当前控件的局部规则，再回退到最近的有效全局绑定。</summary>
    public static class UIAudioRouter
    {
        /// <summary>每个绑定独立持有，可乱序释放。</summary>
        private static readonly List<ProfileBinding> Bindings = new();
        /// <summary>未接入时使用键鼠。</summary>
        public static Func<UIAudioDevice> DeviceResolver { get; set; }
        /// <summary>过滤程序模拟输入。</summary>
        public static Func<bool> ProgrammaticInputDetector { get; set; }
        /// <summary>由应用接入实际播放器。</summary>
        public static Action<AudioClip> AudioPlayer { get; set; }

        /// <summary>关闭域重载时也不沿用前一次运行的委托。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Bindings.Clear();
            DeviceResolver = null;
            ProgrammaticInputDetector = null;
            AudioPlayer = null;
        }

        /// <summary>返回本次绑定的释放句柄。</summary>
        public static IDisposable Bind(UIAudioProfile profile)
        {
            if (!profile) return null;
            var binding = new ProfileBinding(profile);
            Bindings.Add(binding);
            return binding;
        }

        /// <summary>局部覆盖仍须有全局绑定，禁用的覆盖组件不参与。</summary>
        public static void Raise(Component source, UIAudioCue cue)
        {
            // 最后绑定的配置优先。资源可能先于绑定句柄销毁，因此只从末尾清到第一份有效配置。
            while (Bindings.Count > 0 && !Bindings[^1].Profile) Bindings.RemoveAt(Bindings.Count - 1);

            // 局部规则只能覆盖全局配置，不能在没有全局绑定时独立播放。
            var play = AudioPlayer;
            if (Bindings.Count == 0 || play == null) return;
            var profile = Bindings[^1].Profile;

            // 输入信息由项目提供；未接入时不过滤模拟输入，按键鼠匹配音效。
            if (ProgrammaticInputDetector?.Invoke() == true) return;
            var device = DeviceResolver?.Invoke() ?? UIAudioDevice.KeyboardMouse;

            // 普通按钮的业务监听可能在同一次点击内先隐藏窗口，仍应尊重该控件的静音策略。
            if (source && source.TryGetComponent<UIAudioOverride>(out var local) && local.enabled)
            {
                // Silent 连局部音效也不播；其他模式优先用局部音效，命中后不再叠加全局音效。
                if (local.Mode == UIAudioOverrideMode.Silent) return;
                if (local.TryGetClip(cue, device, out var localClip))
                {
                    play(localClip);
                    return;
                }

                // 局部未命中时，Exclusive 保持静音，只有 Fallback 继续查全局配置。
                if (local.Mode == UIAudioOverrideMode.Exclusive) return;
            }

            if (profile.TryGetClip(cue, device, out var clip)) play(clip);
        }

        /// <summary>释放身份与 Unity 资源的销毁顺序无关。</summary>
        private sealed class ProfileBinding : IDisposable
        {
            /// <summary>本次绑定的配置。</summary>
            public readonly UIAudioProfile Profile;
            /// <summary>即使绑定相同配置也创建独立身份。</summary>
            public ProfileBinding(UIAudioProfile profile) => Profile = profile;
            /// <summary>重复释放不会移除其他同配置绑定。</summary>
            public void Dispose() => Bindings.Remove(this);
        }
    }
}
