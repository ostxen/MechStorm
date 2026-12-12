using System;
using UnityEngine;

namespace ActionSequenceEditor.Presentation
{
    /// <summary>片段局部帧与序列秒数间的换算，首帧从零计。</summary>
    public readonly struct FrameGrid
    {
        /// <summary>片段在序列上的起点。</summary>
        public readonly float Start;
        /// <summary>源帧率。</summary>
        public readonly float Rate;
        /// <summary>可用时长，不超过裁剪后的片段。</summary>
        private readonly float length;
        /// <summary>可定位的最后一个完整帧。</summary>
        public int Last => Mathf.FloorToInt(length * Rate + .0001f);
        /// <summary>从真实时间范围建立帧网格。</summary>
        public FrameGrid(float start, float length, float rate) { Start = start; this.length = length; Rate = rate; }
        /// <summary>连续时间最近的帧。</summary>
        public int FrameAt(float time) => Mathf.Clamp(Mathf.RoundToInt((time - Start) * Rate), 0, Last);
        /// <summary>按整数帧定位，不累加浮点时间步长。</summary>
        public float TimeAt(int frame) => Start + Mathf.Min(length, Mathf.Clamp(frame, 0, Last) / Rate);
    }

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
        /// <summary>当前片段可选的时间基准。</summary>
        internal Func<FrameGrid?> FrameSource { get; set; }
        /// <summary>没有源动画时使用偏好中的帧率。</summary>
        internal Func<float> DefaultRate { get; set; }
        /// <summary>仅切换本窗口的刻度显示。</summary>
        public bool ShowFrames { get; set; }
        /// <summary>工具栏和刻度共用的时间基准。</summary>
        public FrameGrid Frames => FrameSource?.Invoke() ?? new FrameGrid(0, control.Length, DefaultRate?.Invoke() ?? 30);
        /// <summary>帧制刻度从当前片段起点对齐；秒制保留原时间轴原点。</summary>
        public (float origin, float major, float minor, float rate) Ruler(float scale, float[] steps)
        {
            var grid = ShowFrames ? Frames : default;
            var rate = ShowFrames ? grid.Rate : 1f;
            var index = Array.FindIndex(steps, value => (!ShowFrames || value >= 1) && value * scale / rate > 50);
            var major = index < 0 ? 1000000 : steps[index];
            var minor = index > 0 ? steps[index - 1] : .01f;
            return (grid.Start, major / rate, Mathf.Max(ShowFrames ? 1f : .01f, minor) / rate, rate);
        }
        /// <summary>帧输入与步进都停在指定姿势。</summary>
        public void SeekFrame(int frame)
        {
            if (Playing) control.SetPaused(true);
            Seek(Frames.TimeAt(frame));
        }
        /// <summary>未提供动画帧率的秒制文档沿用原步长。</summary>
        private void Step(bool forward)
        {
            if (Playing) control.SetPaused(true);
            var source = FrameSource?.Invoke();
            if (!source.HasValue && !ShowFrames) { control.Step(forward); return; }
            var grid = source ?? Frames;
            var local = (Time - grid.Start) * grid.Rate;
            var frame = forward ? Mathf.FloorToInt(local + .0001f) + 1 : Mathf.CeilToInt(local - .0001f) - 1;
            var time = grid.TimeAt(frame);
            if (forward && time <= Time && Time < control.Length) time = Mathf.Min(control.Length, grid.Start + frame / grid.Rate);
            if (!forward && time >= Time && Time > 0) time = Mathf.Max(0, grid.Start + frame / grid.Rate);
            Seek(time);
        }
        /// <summary>时间轴未被文本输入或手势占用时处理无修饰键快捷操作。</summary>
        public bool Shortcut(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.LeftArrow: Invoke(PlaybackIntent.Previous); break;
                case KeyCode.RightArrow: Invoke(PlaybackIntent.Next); break;
                case KeyCode.Space: Invoke(Playing ? PlaybackIntent.TogglePause : PlaybackIntent.TogglePlay); break;
                default: return false;
            }
            return true;
        }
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
                case PlaybackIntent.Previous: Step(false); break;
                case PlaybackIntent.TogglePlay: if (control.Playing) control.Stop(); else control.Play(); break;
                case PlaybackIntent.TogglePause: control.SetPaused(!control.Paused); break;
                case PlaybackIntent.Next: Step(true); break;
                case PlaybackIntent.Last: Seek(control.Length); break;
                case PlaybackIntent.ToggleRange: control.RangePlaybackEnabled = !control.RangePlaybackEnabled; break;
                default: throw new ArgumentOutOfRangeException(nameof(intent));
            }
        }
    }
}
