using TEngine.Extensions.UGUI.Feedback;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TEngine.Extensions.UGUI
{
    /// <summary>保留原生单击和导航；双击等待与当前按压相互独立。</summary>
    [AddComponentMenu("TEngine/UI/ButtonEx")]
    [DisallowMultipleComponent]
    public class ButtonEx : Button
    {
        /// <summary>取消后仍等待所属指针松开，以便配对清理。</summary>
        private enum PressState { Idle, Pressed, LongPressed, Cancelled }

        /// <summary>允许单击和导航确认。</summary>
        public bool canClick = true;
        /// <summary>单击、双击和确认共用的冷却秒数，零表示不限制。</summary>
        [Min(0)] public float clickCooldown;
        /// <summary>开启后仅指针单击需要等待。</summary>
        public bool canDoubleClick;
        /// <summary>两次有效点击之间的最长秒数。</summary>
        [Min(0)] public float doubleClickInterval = 0.1f;
        /// <summary>双击成立时不再派发单击。</summary>
        public ButtonClickedEvent onDoubleClick = new();
        /// <summary>允许持续按住触发。</summary>
        public bool canLongPress;
        /// <summary>一次按压仅响应一次长按。</summary>
        public bool responseOnceByPress;
        /// <summary>首次长按等待秒数。</summary>
        [Min(0)] public float longPressDuration = 1f;
        /// <summary>重复间隔，零表示逐帧响应。</summary>
        [Min(0)] public float longPressInterval = 0.05f;
        /// <summary>首次和后续长按事件。</summary>
        public ButtonClickedEvent onPress = new();
        /// <summary>有效主指针按下。</summary>
        public UnityEvent<PointerEventData> onPointerDown = new();
        /// <summary>所属指针松开，包括中途取消。</summary>
        public UnityEvent<PointerEventData> onPointerUp = new();
        /// <summary>禁用交互时仍允许显示提示。</summary>
        public UnityEvent<PointerEventData> onPointerEnter = new();
        /// <summary>指针离开时关闭提示。</summary>
        public UnityEvent<PointerEventData> onPointerExit = new();

        /// <summary>当前按压阶段。</summary>
        private PressState _state;
        /// <summary>首次或下一次重复长按的截止时间。</summary>
        private double _nextPress;
        /// <summary>非空时等待第二次点击。</summary>
        private double? _clickDeadline;
        /// <summary>下一次允许提交点击的时间。</summary>
        private double _nextClick;
        /// <summary>所属指针；松开时释放。</summary>
        public int? PointerId { get; private set; }
        /// <summary>当前仍有指针按住。</summary>
        public bool IsDown => PointerId.HasValue;
        /// <summary>本次按压已触发长按且尚未取消。</summary>
        public bool IsLongPressed => _state == PressState.LongPressed;

        /// <summary>失焦或禁用组件时清空未完成的手势。</summary>
        protected override void InstantClearState()
        {
            PointerId = null;
            _state = PressState.Idle;
            _clickDeadline = null;
            base.InstantClearState();
        }

        /// <summary>自身或父级禁用交互时，旧输入不得在恢复后生效。</summary>
        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (state == SelectionState.Disabled)
            {
                _clickDeadline = null;
                if (IsDown) _state = PressState.Cancelled;
            }
            base.DoStateTransition(state, instant);
        }

        /// <summary>只为有计时需求的交互读取时钟。</summary>
        private void Update()
        {
            if (_clickDeadline.HasValue || (IsDown && canLongPress)) Tick(Time.unscaledTimeAsDouble);
        }

        /// <summary>一帧最多响应一次长按，不补发卡顿期间的事件。</summary>
        private void Tick(double now)
        {
            if (_clickDeadline <= now) ResolveSingle(now);
            if (!canLongPress || now < _nextPress || !IsActive() || !IsInteractable()) return;
            if (_state != PressState.Pressed && (_state != PressState.LongPressed || responseOnceByPress)) return;
            _state = PressState.LongPressed;
            _nextPress = now + longPressInterval;
            onPress.Invoke();
        }

        /// <summary>仅首个主指针可以取得本次按压。</summary>
        public override void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (IsDown || !IsActive() || !IsInteractable())
            {
                eventData.eligibleForClick = false;
                return;
            }
            base.OnPointerDown(eventData);
            if (!IsActive() || !IsInteractable()) return;
            PointerId = eventData.pointerId;
            _state = PressState.Pressed;
            if (canLongPress) _nextPress = Time.unscaledTimeAsDouble + longPressDuration;
            Feedback(UIAudioCue.PointerDown);
            onPointerDown.Invoke(eventData);
        }

        /// <summary>UGUI 先投递 Up 再判断 Click，取消资格只作用于本轮事件。</summary>
        public override void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || PointerId != eventData.pointerId) return;
            if (_state != PressState.Pressed || !IsInteractable() || eventData.dragging) eventData.eligibleForClick = false;
            PointerId = null;
            _state = PressState.Idle;
            base.OnPointerUp(eventData);
            if (IsInteractable()) Feedback(UIAudioCue.PointerUp);
            onPointerUp.Invoke(eventData);
        }

        /// <summary>悬停提示独立于交互资格。</summary>
        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            if (IsInteractable()) Feedback(UIAudioCue.PointerEnter);
            onPointerEnter.Invoke(eventData);
        }

        /// <summary>长按移出后不重新计时；普通按钮保留原生移回点击。</summary>
        public override void OnPointerExit(PointerEventData eventData)
        {
            base.OnPointerExit(eventData);
            if (PointerId == eventData.pointerId && (canLongPress || IsLongPressed)) _state = PressState.Cancelled;
            if (IsInteractable()) Feedback(UIAudioCue.PointerExit);
            onPointerExit.Invoke(eventData);
        }

        /// <summary>同对象拖拽必须显式结束点击和长按资格。</summary>
        internal bool TryBeginDrag(PointerEventData data)
        {
            if (!IsActive() || !IsInteractable() || PointerId != data.pointerId) return false;
            _state = PressState.Cancelled;
            data.eligibleForClick = false;
            return true;
        }

        /// <summary>普通点击同步走原生 Button；仅双击判定需要等待。</summary>
        public override void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !IsActive() || !IsInteractable() ||
                !eventData.eligibleForClick || eventData.dragging || IsDown) return;
            double now = Time.unscaledTimeAsDouble;
            if (_clickDeadline <= now) ResolveSingle(now);
            if (!IsActive() || !IsInteractable()) return;
            Feedback(UIAudioCue.Click);
            if (!canDoubleClick || doubleClickInterval <= 0)
            {
                _clickDeadline = null;
                if (canClick && AcceptClick(now)) base.OnPointerClick(eventData);
                return;
            }
            if (!_clickDeadline.HasValue)
            {
                _clickDeadline = now + doubleClickInterval;
                return;
            }
            _clickDeadline = null;
            if (AcceptClick(now)) onDoubleClick.Invoke();
        }

        /// <summary>导航确认不参与指针双击判定。</summary>
        public override void OnSubmit(BaseEventData eventData)
        {
            if (!canClick || !AcceptClick(Time.unscaledTimeAsDouble)) return;
            Feedback(UIAudioCue.Click);
            base.OnSubmit(eventData);
        }

        /// <summary>先消耗待定点击，回调内的重新输入属于下一轮。</summary>
        private void ResolveSingle(double now)
        {
            _clickDeadline = null;
            if (canClick && AcceptClick(now)) onClick.Invoke();
        }

        /// <summary>仅最终业务事件占用冷却，双击的两个输入不互相拦截。</summary>
        private bool AcceptClick(double now)
        {
            if (!IsActive() || !IsInteractable()) return false;
            if (clickCooldown > 0f && now < _nextClick) return false;
            _nextClick = clickCooldown > 0f ? now + clickCooldown : 0d;
            return true;
        }

        /// <summary>交互反馈由路由解析设备和音效。</summary>
        private void Feedback(UIAudioCue cue) => UIAudioRouter.Raise(this, cue);
    }
}
