using System;
using ActionSequenceEditor.Presentation;
using ActionSequenceEditor.Presentation.Timeline;
using UnityEngine;
using UnityEngine.UIElements;

namespace ActionSequenceEditor.Views.UIToolkit
{
    /// <summary>只转换原生局部坐标、焦点和捕获，手势及快捷键规则由Presenter执行。</summary>
    internal sealed class TimelineInputAdapter : IDisposable
    {
        /// <summary>输入所关联的时间轴画布。</summary>
        private readonly TimelineCanvas canvas;
        /// <summary>属性路径的起始对象。</summary>
        private readonly VisualElement root;
        /// <summary>驱动本视图的控制器。</summary>
        private readonly TimelinePresenter presenter;
        /// <summary>正在处理输入的指针标识。</summary>
        private int pointer = -1;
        /// <summary>标记正在释放捕获以及适配器是否已释放。</summary>
        private bool releasing, disposed;
        /// <summary>当前输入对应的时间轴区域。</summary>
        private TimelineRegion region;
        /// <summary>当前捕获的指针编号。</summary>
        public int PointerId => pointer;
        /// <summary>用输入所关联的时间轴画布和属性路径的起始对象初始化 TimelineInputAdapter。</summary>
        public TimelineInputAdapter(TimelineCanvas canvas, VisualElement root, TimelinePresenter presenter)
        {
            this.canvas = canvas; this.root = root; this.presenter = presenter;
            canvas.RegisterCallback<PointerDownEvent>(Down); canvas.RegisterCallback<PointerMoveEvent>(Move); canvas.RegisterCallback<PointerUpEvent>(Up);
            canvas.RegisterCallback<PointerCaptureOutEvent>(CaptureOut); canvas.RegisterCallback<PointerLeaveEvent>(Leave);
            canvas.RegisterCallback<WheelEvent>(Wheel); canvas.RegisterCallback<DetachFromPanelEvent>(Detach);
            root.RegisterCallback<PointerDownEvent>(HeaderDown); root.RegisterCallback<PointerMoveEvent>(HeaderMove); root.RegisterCallback<PointerUpEvent>(HeaderUp);
            root.RegisterCallback<WheelEvent>(HeaderWheel); root.RegisterCallback<KeyDownEvent>(Key, TrickleDown.TrickleDown);
        }
        /// <summary>按当前指针标识获取或释放捕获。</summary>
        public void Capture(bool value)
        {
            if (value) { if (pointer >= 0) canvas.CapturePointer(pointer); return; }
            var previous = pointer; pointer = -1;
            if (previous < 0 || !canvas.HasPointerCapture(previous)) return;
            releasing = true;
            try { canvas.ReleasePointer(previous); } finally { releasing = false; }
        }
        /// <summary>此次输入使用的按键。</summary>
        private static PointerButton Button(int value) => value == 2 ? PointerButton.Middle : value == 1 ? PointerButton.Secondary : PointerButton.Primary;
        /// <summary>从按下位置识别新的手势。</summary>
        private void Down(PointerDownEvent e)
        {
            if (pointer >= 0) return;
            if (e.button == 1 || IsControl(e.target as VisualElement)) return;
            canvas.Focus(); pointer = e.pointerId; region = TimelineRegion.Body;
            var point = canvas.WorldToLocal(e.position);
            presenter.Pointer(new PointerInput(PointerAction.Down, point.x, point.y, Button(e.button), e.ctrlKey, e.shiftKey));
            if (presenter.Mode == TimelineGestureMode.Idle) pointer = -1;
            e.StopPropagation();
        }
        /// <summary>判断事件目标是否为独立控件。</summary>
        private static bool IsControl(VisualElement target)
        {
            for (var item = target; item != null; item = item.parent)
                if (item is Button || item.name == "timeline-welcome") return true;
            return false;
        }
        /// <summary>把指针移动转交给当前手势。</summary>
        private void Move(PointerMoveEvent e)
        {
            if (region == TimelineRegion.Ruler && pointer >= 0) { SendRuler(PointerAction.Move, e.position, e.button, e.ctrlKey, e.shiftKey); e.StopPropagation(); return; }
            if (pointer >= 0 && pointer != e.pointerId) return;
            var point = canvas.WorldToLocal(e.position);
            presenter.Pointer(new PointerInput(PointerAction.Move, point.x, point.y, Button(e.button), e.ctrlKey, e.shiftKey));
            if (pointer >= 0) e.StopPropagation();
        }
        /// <summary>结束本次按键或指针操作。</summary>
        private void Up(PointerUpEvent e)
        {
            if (pointer != e.pointerId) return;
            if (region == TimelineRegion.Ruler) SendRuler(PointerAction.Up, e.position, e.button, e.ctrlKey, e.shiftKey);
            else
            {
                var point = canvas.WorldToLocal(e.position);
                presenter.Pointer(new PointerInput(PointerAction.Up, point.x, point.y, Button(e.button), e.ctrlKey, e.shiftKey));
            }
            e.PreventDefault(); e.StopImmediatePropagation();
        }
        /// <summary>判断指针是否位于刻度尺内。</summary>
        private bool InRuler(Vector2 point) => point.y >= 20 && point.y < 40 && point.x >= canvas.Left;
        /// <summary>处理在标题区域按下的指针。</summary>
        private void HeaderDown(PointerDownEvent e)
        {
            if (pointer >= 0) return;
            var point = root.WorldToLocal(e.position); if (e.button != 0 || !InRuler(point)) return;
            canvas.Focus(); pointer = e.pointerId; region = TimelineRegion.Ruler;
            presenter.Pointer(new PointerInput(PointerAction.Down, point.x, 0, PointerButton.Primary, e.ctrlKey, e.shiftKey, TimelineRegion.Ruler));
            e.PreventDefault(); e.StopPropagation();
        }
        /// <summary>将刻度尺输入转交给时间轴。</summary>
        private void SendRuler(PointerAction action, Vector3 position, int button, bool control, bool shift)
        {
            var point = root.WorldToLocal(position);
            var inside = point.x >= 0 && point.x < root.contentRect.width && point.y >= 0 && point.y < root.contentRect.height;
            presenter.Pointer(new PointerInput(action, inside ? point.x : -1, 0, Button(button), control, shift, TimelineRegion.Ruler));
        }
        /// <summary>处理标题区域内的指针移动。</summary>
        private void HeaderMove(PointerMoveEvent e)
        { if (region == TimelineRegion.Ruler && pointer == e.pointerId) { SendRuler(PointerAction.Move, e.position, e.button, e.ctrlKey, e.shiftKey); e.StopPropagation(); } }
        /// <summary>处理标题区域中的指针释放。</summary>
        private void HeaderUp(PointerUpEvent e)
        { if (region == TimelineRegion.Ruler && pointer == e.pointerId) Up(e); }
        /// <summary>处理鼠标滚轮输入。</summary>
        private void Wheel(WheelEvent e)
        { var point = canvas.WorldToLocal(e.mousePosition); presenter.Wheel(new WheelInput(point.x, point.y, e.delta.y)); e.StopPropagation(); }
        /// <summary>处理标题区域收到的滚轮事件。</summary>
        private void HeaderWheel(WheelEvent e)
        { var point = root.WorldToLocal(e.mousePosition); if (!InRuler(point)) return; presenter.Wheel(new WheelInput(point.x, 0, e.delta.y)); e.StopPropagation(); }
        /// <summary>处理时间轴快捷键，避免抢占文本输入。</summary>
        private void Key(KeyDownEvent e)
        {
            for (var item = e.target as VisualElement; item != null; item = item.parent)
                if (item.ClassListContains("unity-base-text-field")) return;
            if (pointer < 0 && !e.ctrlKey && !e.commandKey && !e.shiftKey && !e.altKey && canvas.Shortcut(e.keyCode))
            {
                e.PreventDefault(); e.StopImmediatePropagation(); return;
            }
            TimelineKey? key = e.keyCode == KeyCode.Escape ? TimelineKey.Escape : e.keyCode == KeyCode.Delete ? TimelineKey.Delete : (TimelineKey?)null;
            if (e.ctrlKey || e.commandKey)
                switch (e.keyCode)
                {
                    case KeyCode.C: key = TimelineKey.Copy; break;
                    case KeyCode.X: key = TimelineKey.Cut; break;
                    case KeyCode.V: key = TimelineKey.Paste; break;
                    case KeyCode.D: key = TimelineKey.Duplicate; break;
                    case KeyCode.S: key = TimelineKey.Save; break;
                    case KeyCode.Z: key = e.shiftKey ? TimelineKey.Redo : TimelineKey.Undo; break;
                }
            if (!key.HasValue) return;
            presenter.Key(new KeyInput(key.Value)); e.StopPropagation(); e.PreventDefault();
        }
        /// <summary>失去指针捕获时取消未完成的操作。</summary>
        private void CaptureOut(PointerCaptureOutEvent e) { if (!releasing && pointer >= 0) presenter.Cancel(); }
        /// <summary>处理指针离开区域。</summary>
        private void Leave(PointerLeaveEvent e) { if (pointer < 0) presenter.Pointer(new PointerInput(PointerAction.Move, -1, -1)); }
        /// <summary>解除视图或输入绑定。</summary>
        private void Detach(DetachFromPanelEvent e) { if (!disposed) presenter.Cancel(); }
        /// <summary>解除绑定并释放本实例持有的资源。</summary>
        public void Dispose()
        {
            if (disposed) return; disposed = true;
            canvas.UnregisterCallback<PointerDownEvent>(Down); canvas.UnregisterCallback<PointerMoveEvent>(Move); canvas.UnregisterCallback<PointerUpEvent>(Up);
            canvas.UnregisterCallback<PointerCaptureOutEvent>(CaptureOut); canvas.UnregisterCallback<PointerLeaveEvent>(Leave);
            canvas.UnregisterCallback<WheelEvent>(Wheel); canvas.UnregisterCallback<DetachFromPanelEvent>(Detach);
            root.UnregisterCallback<PointerDownEvent>(HeaderDown); root.UnregisterCallback<PointerMoveEvent>(HeaderMove); root.UnregisterCallback<PointerUpEvent>(HeaderUp);
            root.UnregisterCallback<WheelEvent>(HeaderWheel); root.UnregisterCallback<KeyDownEvent>(Key, TrickleDown.TrickleDown);
        }
    }
}
