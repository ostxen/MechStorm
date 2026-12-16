using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TEngine.Extensions.UGUI
{
    /// <summary>仅在按压和恢复过程中持有目标缩放。</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("TEngine/UI/Press Scale Feedback")]
    public sealed class PressScaleFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        /// <summary>留空时缩放自身。</summary>
        public GameObject target;
        /// <summary>相对按下前的缩放倍率。</summary>
        public Vector3 pressedScale = new(0.95f, 0.95f, 0.95f);
        /// <summary>完整单程秒数。</summary>
        [Min(0)] public float duration = 0.1f;
        /// <summary>本轮动画目标。</summary>
        private Transform _target;
        /// <summary>按下前的基准。</summary>
        private Vector3 _origin;
        /// <summary>当前压缩进度。</summary>
        private float _progress;
        /// <summary>驱动动画的主指针。</summary>
        private int? _pointer;
        /// <summary>同对象按钮的交互资格。</summary>
        private Selectable _control;

        /// <summary>空闲时不读取时钟或写回 Transform。</summary>
        private void Update()
        {
            if (!_target) return;
            if (_pointer.HasValue && _control && (!_control.IsActive() || !_control.IsInteractable())) _pointer = null;
            if (_pointer.HasValue && _progress == 1f) return;
            Advance(Time.unscaledDeltaTime);
        }

        /// <summary>按下和释放共享固定端点，反向时沿当前进度返回。</summary>
        private void Advance(float delta)
        {
            _progress = Mathf.MoveTowards(_progress, _pointer.HasValue ? 1f : 0f, duration <= 0f ? 1f : delta / duration);
            _target.localScale = Vector3.LerpUnclamped(_origin, Vector3.Scale(_origin, pressedScale), _progress);
            if (!_pointer.HasValue && _progress == 0f) _target = null;
        }

        /// <summary>仅新一轮按压捕获原始缩放。</summary>
        public void OnPointerDown(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || _pointer.HasValue) return;
            if (TryGetComponent(out _control) && (!_control.IsActive() || !_control.IsInteractable())) return;
            // 按钮可能在此回调之前或之后接收 Down；只拒绝明确属于另一指针的按压。
            if (_control is ButtonEx button && button.PointerId is int owner && owner != data.pointerId) return;
            _pointer = data.pointerId;
            if (!_target)
            {
                _target = target ? target.transform : transform;
                _origin = _target.localScale;
            }
            if (duration <= 0f) Advance(0f);
        }

        /// <summary>所属指针松开时恢复。</summary>
        public void OnPointerUp(PointerEventData data)
        {
            if (_pointer != data.pointerId) return;
            _pointer = null;
            if (_target && duration <= 0f) Advance(0f);
        }

        /// <summary>离开后不保留按压外观。</summary>
        public void OnPointerExit(PointerEventData data) => OnPointerUp(data);

        /// <summary>同对象拖拽不会收到 UGUI 提前派发的 Up。</summary>
        internal void CancelDragPress(PointerEventData data) => OnPointerUp(data);

        /// <summary>窗口切走时可能收不到松开事件。</summary>
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) ResetScale();
        }

        private void OnDisable() => ResetScale();

        /// <summary>中断时立即归还目标，不等待下一帧。</summary>
        private void ResetScale()
        {
            if (_target) _target.localScale = _origin;
            _target = null;
            _progress = 0f;
            _pointer = null;
        }
    }
}
