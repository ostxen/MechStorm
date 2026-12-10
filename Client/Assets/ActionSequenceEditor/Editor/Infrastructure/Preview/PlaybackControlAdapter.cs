using System;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Presentation;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>连接应用播放、时钟和偏好，不引用具体采样器或默认宿主。</summary>
    public sealed class PlaybackControlAdapter : IPlaybackControl
    {
        /// <summary>控制预览播放的入口。</summary>
        private readonly SequencePlayback playback;
        /// <summary>驱动序列预览的采样器。</summary>
        private readonly ISequenceSampler sampler;
        /// <summary>提供编辑器时间的时钟。</summary>
        private readonly IEditorClock clock;
        /// <summary>当前编辑器偏好设置。</summary>
        private readonly SettingsSession settings;
        /// <summary>判断当前状态是否允许播放。</summary>
        private readonly Func<bool> canPlay;
        /// <summary>用控制预览播放的入口和驱动序列预览的采样器初始化 PlaybackControlAdapter。</summary>
        public PlaybackControlAdapter(SequencePlayback playback, ISequenceSampler sampler, IEditorClock clock, SettingsSession settings, Func<bool> canPlay)
        {
            this.playback = playback ?? throw new ArgumentNullException(nameof(playback));
            this.sampler = sampler ?? throw new ArgumentNullException(nameof(sampler));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.canPlay = canPlay ?? throw new ArgumentNullException(nameof(canPlay));
        }
        /// <summary>序列是否正在播放。</summary>
        public bool Playing => playback.IsPlaying;
        /// <summary>播放是否已暂停。</summary>
        public bool Paused => playback.IsPaused;
        /// <summary>是否在选定区间内播放。</summary>
        public bool RangePlaybackEnabled { get => playback.RangePlaybackEnabled; set => playback.RangePlaybackEnabled = value; }
        /// <summary>时间轴位置（秒）。</summary>
        public float Time => sampler.CurrentTime;
        /// <summary>时间轴上的时长（秒）。</summary>
        public float Length => sampler.Length;
        /// <summary>开始或恢复序列播放。</summary>
        public void Play() { if (canPlay()) playback.Play(clock.PlaybackTime); }
        /// <summary>停止当前播放。</summary>
        public void Stop() => playback.Stop();
        /// <summary>暂停或恢复播放时钟。</summary>
        public void SetPaused(bool paused) => playback.SetPaused(paused);
        /// <summary>将播放头定位到指定时间。</summary>
        public void Seek(float time) => sampler.Sample(time);
        /// <summary>按指定方向移动一个时间步。</summary>
        public void Step(bool forward)
        {
            var interval = settings.Current.SnapInterval;
            if (forward) playback.StepForward(interval);
            else playback.StepBackward(interval);
        }
    }
}
