using System;

namespace ActionSequenceEditor.Application
{
    /// <summary>播放状态拥有一次运行代次，业务回调停止后不得继续循环采样。</summary>
    public sealed class SequencePlayback : IDisposable
    {
        /// <summary>驱动序列预览的采样器。</summary>
        private readonly ISequenceSampler sampler;
        /// <summary>播放时钟是否在运行。</summary>
        public bool IsPlaying { get; private set; }
        /// <summary>播放是否已暂停。</summary>
        public bool IsPaused { get; private set; }
        /// <summary>是否在选定区间内播放。</summary>
        public bool RangePlaybackEnabled { get; set; }
        /// <summary>上一帧读取的时钟值，用于计算实际经过的时间。</summary>
        private float previousClockTime;
        /// <summary>区分不同运行周期的标识。</summary>
        private long generation;
        /// <summary>是否已释放此实例。</summary>
        private bool disposed;
        /// <summary>开始播放时发出的通知。</summary>
        public event Action Played;
        /// <summary>停止播放时发出的通知。</summary>
        public event Action Stopped;

        /// <summary>用驱动序列预览的采样器初始化 SequencePlayback。</summary>
        public SequencePlayback(ISequenceSampler sampler)
        {
            this.sampler = sampler ?? throw new ArgumentNullException(nameof(sampler));
            sampler.Faulted += OnFaulted;
        }
        /// <summary>采样失败时结束当前播放。</summary>
        private void OnFaulted() { generation++; IsPlaying = false; IsPaused = false; }
        /// <summary>解除绑定并释放本实例持有的资源。</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true; sampler.Faulted -= OnFaulted;
            try { Stop(false); }
            finally { Played = null; Stopped = null; }
        }
        /// <summary>开始或恢复序列播放。</summary>
        public void Play(float now)
        {
            if (!sampler.HasSequence) return;
            var runGeneration = ++generation;
            previousClockTime = now; IsPaused = false; IsPlaying = true;
            try
            {
                if (RangePlaybackEnabled)
                {
                    var min = sampler.RangeMin;
                    var max = Math.Min(sampler.RangeMax, sampler.Length);
                    if (max <= min) { Stop(); return; }
                    if (sampler.CurrentTime < min || sampler.CurrentTime >= max) sampler.Sample(min);
                    if (generation != runGeneration) return;
                }
                Played?.Invoke();
            }
            catch { if (generation == runGeneration) Stop(false); throw; }
        }
        /// <summary>暂停或恢复播放时钟。</summary>
        public void SetPaused(bool paused) => IsPaused = paused;
        /// <summary>停止当前播放。</summary>
        public void Stop(bool notify = true)
        {
            generation++;
            sampler.CurrentTime = 0;
            IsPlaying = false; IsPaused = false;
            try { if (notify) Stopped?.Invoke(); }
            finally { sampler.Reset(); }
        }
        /// <summary>前进一步；从终点步进时回到起点。</summary>
        public void StepForward(float interval) => sampler.Sample(Math.Abs(sampler.CurrentTime - sampler.Length) < .00001f ? 0 : sampler.CurrentTime + interval);
        /// <summary>后退一步；从起点步进时回到终点。</summary>
        public void StepBackward(float interval) => sampler.Sample(sampler.CurrentTime == 0 ? sampler.Length : sampler.CurrentTime - interval);
        /// <summary>按当前输入推进状态。</summary>
        public bool Update(float now, float timeScale)
        {
            var delta = (now - previousClockTime) * timeScale;
            var runGeneration = generation;
            previousClockTime = now;
            if (!sampler.HasSequence || !IsPlaying || IsPaused) return false;
            var min = RangePlaybackEnabled ? sampler.RangeMin : 0;
            var max = RangePlaybackEnabled ? Math.Min(sampler.RangeMax, sampler.Length) : sampler.Length;
            if (max <= min) { Stop(); return true; }
            if (sampler.CurrentTime + delta >= max)
            {
                var length = max - min;
                var elapsed = sampler.CurrentTime + delta - max;
                var remainder = elapsed - (float)Math.Floor(elapsed / length) * length;
                var next = min + Math.Max(0, Math.Min(remainder, length));
                sampler.Sample(max);
                if (generation != runGeneration || !IsPlaying || IsPaused) return true;
                sampler.Reset();
                if (generation != runGeneration || !IsPlaying || IsPaused) return true;
                sampler.Sample(next);
            }
            else sampler.Sample(sampler.CurrentTime + delta);
            return true;
        }
    }

}
