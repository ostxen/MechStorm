namespace ActionSequenceEditor.Presentation
{
    /// <summary>播放协调能力由宿主适配，Presenter不持有Unity预览资源。</summary>
    public interface IPlaybackControl
    {
        /// <summary>序列是否正在播放。</summary>
        bool Playing { get; }
        /// <summary>播放是否已暂停。</summary>
        bool Paused { get; }
        /// <summary>是否在选定区间内播放。</summary>
        bool RangePlaybackEnabled { get; set; }
        /// <summary>时间轴位置（秒）。</summary>
        float Time { get; }
        /// <summary>时间轴上的时长（秒）。</summary>
        float Length { get; }
        /// <summary>开始或恢复序列播放。</summary>
        void Play();
        /// <summary>停止当前播放。</summary>
        void Stop();
        /// <summary>暂停或恢复播放时钟。</summary>
        void SetPaused(bool paused);
        /// <summary>将播放头定位到指定时间。</summary>
        void Seek(float time);
        /// <summary>按指定方向移动一个时间步。</summary>
        void Step(bool forward);
    }
    /// <summary>播放控制器可接收的操作。</summary>
    public enum PlaybackIntent { First, Previous, TogglePlay, TogglePause, Next, Last, ToggleRange }
}
