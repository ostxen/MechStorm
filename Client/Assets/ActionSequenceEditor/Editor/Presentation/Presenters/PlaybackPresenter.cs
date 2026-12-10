using System;

namespace ActionSequenceEditor.Presentation
{
    /// <summary>将双UI播放按钮与快捷意图解释为共享播放协调操作。</summary>
    public sealed class PlaybackPresenter
    {
        /// <summary>当前播放或输入的控制入口。</summary>
        private readonly IPlaybackControl control;
        /// <summary>序列是否正在播放。</summary>
        public bool Playing => control.Playing;
        /// <summary>播放是否已暂停。</summary>
        public bool Paused => control.Paused;
        /// <summary>是否在选定区间内播放。</summary>
        public bool RangePlaybackEnabled => control.RangePlaybackEnabled;
        /// <summary>时间轴位置（秒）。</summary>
        public float Time => control.Time;
        /// <summary>用当前播放或输入的控制入口初始化 PlaybackPresenter。</summary>
        public PlaybackPresenter(IPlaybackControl control) { this.control = control ?? throw new ArgumentNullException(nameof(control)); }
        /// <summary>将播放头定位到指定时间。</summary>
        public void Seek(float time)
        {
            if (float.IsNaN(time) || float.IsInfinity(time)) throw new ArgumentOutOfRangeException(nameof(time));
            control.Seek(Math.Max(0, Math.Min(control.Length, time)));
        }
        /// <summary>执行用户选择的操作。</summary>
        public void Invoke(PlaybackIntent intent)
        {
            switch (intent)
            {
                case PlaybackIntent.First: Seek(0); break;
                case PlaybackIntent.Previous: control.Step(false); break;
                case PlaybackIntent.TogglePlay: if (control.Playing) control.Stop(); else control.Play(); break;
                case PlaybackIntent.TogglePause: control.SetPaused(!control.Paused); break;
                case PlaybackIntent.Next: control.Step(true); break;
                case PlaybackIntent.Last: Seek(control.Length); break;
                case PlaybackIntent.ToggleRange: control.RangePlaybackEnabled = !control.RangePlaybackEnabled; break;
                default: throw new ArgumentOutOfRangeException(nameof(intent));
            }
        }
    }
}
