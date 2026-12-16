using TEngine.Extensions.UGUI.Feedback;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TEngine.Extensions.UGUI
{
    /// <summary>显式接管拖拽；普通列表按钮无需挂载。</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("TEngine/UI/Drag Handler")]
    public sealed class DragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        /// <summary>未配置时位置直接使用屏幕坐标。</summary>
        [SerializeField] private RectTransform coordinateSpace;
        /// <summary>开始拖拽，保留完整指针数据。</summary>
        public UnityEvent<PointerEventData> onBeginDrag = new();
        /// <summary>拖拽移动。</summary>
        public UnityEvent<PointerEventData> onDrag = new();
        /// <summary>已开始的拖拽即使中途禁止交互仍能结束。</summary>
        public UnityEvent<PointerEventData> onEndDrag = new();
        /// <summary>当前有效拖拽的指针。</summary>
        public int? PointerId { get; private set; }
        /// <summary>是否处于拖拽中。</summary>
        public bool IsDragging => PointerId.HasValue;
        /// <summary>同对象控件控制拖拽资格。</summary>
        private Selectable _control;

        /// <summary>将事件转换到指定坐标系。</summary>
        public Vector2 GetPosition(PointerEventData data)
        {
            if (!coordinateSpace) return data.position;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(coordinateSpace, data.position, data.pressEventCamera, out var point);
            return point;
        }

        /// <summary>按钮与拖拽共用同一个指针归属。</summary>
        public void OnBeginDrag(PointerEventData data)
        {
            if (IsDragging || data.button != PointerEventData.InputButton.Left) return;
            TryGetComponent(out _control);
            if (_control is ButtonEx button)
            {
                if (!button.TryBeginDrag(data)) return;
            }
            else if (_control && (!_control.IsActive() || !_control.IsInteractable())) return;
            data.eligibleForClick = false;
            PointerId = data.pointerId;
            if (TryGetComponent<PressScaleFeedback>(out var scale)) scale.CancelDragPress(data);
            onBeginDrag.Invoke(data);
        }

        /// <summary>每次有效移动向反馈路由发送一次请求。</summary>
        public void OnDrag(PointerEventData data)
        {
            if (PointerId != data.pointerId || (_control && (!_control.IsActive() || !_control.IsInteractable()))) return;
            UIAudioRouter.Raise(this, UIAudioCue.Drag);
            onDrag.Invoke(data);
        }

        /// <summary>回调前释放占用。</summary>
        public void OnEndDrag(PointerEventData data)
        {
            if (PointerId != data.pointerId) return;
            PointerId = null;
            onEndDrag.Invoke(data);
        }

        /// <summary>禁用期间可能收不到结束事件。</summary>
        private void OnDisable() => PointerId = null;
    }
}
