using TEngine.Extensions.UGUI.Feedback;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TEngine.Extensions.UGUI
{
    /// <summary>为普通点击对象补充音效，ButtonEx 已自行发送请求。</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("TEngine/UI/Click Sound Feedback")]
    public sealed class ClickSoundFeedback : MonoBehaviour, IPointerClickHandler
    {
        /// <summary>普通按钮只监听实际提交的事件，不在业务回调后重新判断交互状态。</summary>
        private Button _button;

        private void OnEnable()
        {
            if (TryGetComponent(out _button) && _button is not ButtonEx)
                _button.onClick.AddListener(Play);
        }

        private void OnDisable()
        {
            if (_button && _button is not ButtonEx) _button.onClick.RemoveListener(Play);
            _button = null;
        }

        private void Play() => UIAudioRouter.Raise(this, UIAudioCue.Click);

        /// <summary>非按钮控件使用指针事件，ButtonEx 始终自行路由。</summary>
        public void OnPointerClick(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || _button) return;
            if (TryGetComponent<Selectable>(out var control) && (control is Button || !control.IsActive() || !control.IsInteractable())) return;
            Play();
        }
    }
}
