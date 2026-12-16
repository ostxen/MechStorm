using System;
using UnityEngine;

namespace TEngine.Extensions.UGUI.Feedback
{
    /// <summary>在组件启用期间持有一个全局配置绑定。</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("TEngine/UI/Audio Binder")]
    [DefaultExecutionOrder(-500)]
    public sealed class UIAudioBinder : MonoBehaviour
    {
        /// <summary>期望绑定的配置。</summary>
        [SerializeField] private UIAudioProfile profile;
        /// <summary>实际生效的配置。</summary>
        private UIAudioProfile _bound;
        /// <summary>当前绑定句柄。</summary>
        private IDisposable _binding;

        /// <summary>启用时立即切换，禁用时只记录选择。</summary>
        public UIAudioProfile Profile
        {
            get => profile;
            set
            {
                profile = value;
                if (isActiveAndEnabled) RefreshBinding();
            }
        }

        /// <summary>相同配置不改变多个绑定的优先级。</summary>
        private void RefreshBinding()
        {
            if (ReferenceEquals(_bound, profile)) return;
            _binding?.Dispose();
            _bound = profile;
            _binding = UIAudioRouter.Bind(profile);
        }

        /// <summary>按启用顺序覆盖。</summary>
        private void OnEnable() => RefreshBinding();

#if UNITY_EDITOR
        /// <summary>Inspector 直接写序列化字段，不调用属性；在主线程同步。</summary>
        private void Update() => RefreshBinding();
#endif

        /// <summary>只释放自己持有的绑定。</summary>
        private void OnDisable()
        {
            _binding?.Dispose();
            _binding = null;
            _bound = null;
        }
    }
}
