using System;
using ActionSequenceEditor.Presentation;
using ActionSequenceEditor.Presentation.Timeline;
using UnityEditor;
using UnityEngine;

namespace ActionSequenceEditor.Views.IMGUI
{
    /// <summary>逐窗表面装配原生控件、绘制和输入适配，不持有作者手势状态。</summary>
    public sealed class TimelineSurface : ITimelineView, IDisposable
    {
        /// <summary>此视图所属的窗口。</summary>
        private readonly EditorWindow window;
        /// <summary>刻度与快捷键使用宿主的播放头。</summary>
        private readonly ActionSequenceEditor.Presentation.PlaybackPresenter playback;
        /// <summary>本视图使用的控件集合。</summary>
        private readonly TimelineControls controls;
        /// <summary>把原生输入转成时间轴操作的适配器。</summary>
        private readonly TimelineInputAdapter input;
        /// <summary>是否已释放此实例。</summary>
        private bool disposed;
        /// <summary>向视图提供数据和操作的控制器。</summary>
        public TimelinePresenter Presenter { get; }
        /// <summary>视图当前使用的显示状态。</summary>
        public TimelineRenderState State { get; private set; }
        /// <summary>本次操作的错误说明。</summary>
        public string Error { get; private set; }
        /// <summary>用此视图所属的窗口和将窗口与共享会话连接的绑定初始化 TimelineSurface。</summary>
        public TimelineSurface(EditorWindow window, Composition.WindowBinding binding, TimelineWorkspace workspace)
        {
            this.window = window;
            playback = binding.Playback;
            Presenter = binding.CreateTimeline(workspace, this);
            controls = new TimelineControls(Presenter);
            input = new TimelineInputAdapter(Presenter, controls);
        }
        /// <summary>用当前状态刷新视图。</summary>
        public void Render(TimelineRenderState state) { State = state; window.Repaint(); }
        /// <summary>向用户显示操作失败原因。</summary>
        public void ShowError(string message) => Error = message;
        /// <summary>获取或释放指针捕获。</summary>
        public void SetCapture(bool value) => input?.SetCapture(value);
        /// <summary>请求目标节点的上下文菜单。</summary>
        public GenericMenu ContextMenu(float x, float y) => controls.ContextMenu(x, y);

        /// <summary>主体先裁剪，标尺与全宽插入线在窗口坐标绘制，避免被标题区域截断。</summary>
        public void Draw(Rect bounds, Action drawToolBar)
        {
            if (disposed) return;
            input.Begin();
            var body = new Rect(0, 40, bounds.width, Mathf.Max(0, bounds.height - 56));
            Presenter.Resize(new TimelineSize(body.width, body.height, 28, bounds.width, 9));
            var previousColor = GUI.color;
            try { drawToolBar(); }
            finally { GUI.color = previousColor; }
            GUILayout.BeginArea(body);
            try { TimelineRenderer.Body(State); controls.DrawHeaders(); }
            finally { GUILayout.EndArea(); }
            TimelineRenderer.Ruler(State, playback);
            controls.DrawFooter(bounds);
            controls.DrawScroll(body);
            var e = Event.current;
            if (e.type == EventType.KeyDown && !EditorGUIUtility.editingTextField && GUIUtility.hotControl == 0
                && !e.control && !e.command && !e.shift && !e.alt && playback.Shortcut(e.keyCode)) e.Use();
            input.Handle(e, body);
            TimelineRenderer.Insertion(State.Insertion, body.y);
            if (State.ResizeCursor) EditorGUIUtility.AddCursorRect(body, MouseCursor.ResizeHorizontal);
            if (!string.IsNullOrEmpty(Error)) GUI.Label(new Rect(0, bounds.height - 36, bounds.width, 20), Error);
        }
        /// <summary>解除绑定并释放本实例持有的资源。</summary>
        public void Dispose() { if (disposed) return; disposed = true; Presenter.Dispose(); State = null; }
    }
}
