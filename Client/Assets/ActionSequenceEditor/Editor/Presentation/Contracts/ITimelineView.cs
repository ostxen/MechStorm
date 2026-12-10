using ActionSequenceEditor.Presentation.Timeline;

namespace ActionSequenceEditor.Presentation
{
    /// <summary>视图只消费不可变显示快照，并适配本窗口的原生捕获。</summary>
    public interface ITimelineView
    {
        /// <summary>用当前状态刷新视图。</summary>
        void Render(TimelineRenderState state);
        /// <summary>获取或释放指针捕获。</summary>
        void SetCapture(bool captured);
        /// <summary>向用户显示操作失败原因。</summary>
        void ShowError(string message);
    }

    /// <summary>播放头仍共享，时间轴不拥有预览资源或宿主时钟。</summary>
    public interface ITimelinePlayhead
    {
        /// <summary>时间轴位置（秒）。</summary>
        float Time { get; }
        /// <summary>将播放头定位到指定时间。</summary>
        void Seek(float time);
    }
}
