using System;

namespace ActionSequenceEditor.Application
{
    /// <summary>单调时钟驱动调度，墙钟仅用于显示保存时间。</summary>
    public interface IEditorClock
    {
        /// <summary>用于计算时间间隔的时钟读数。</summary>
        double Now { get; }
        /// <summary>推进播放时使用的时钟读数。</summary>
        float PlaybackTime { get; }
        /// <summary>播放采用的时间倍率。</summary>
        float TimeScale { get; }
        /// <summary>用于显示保存时间的本地时刻。</summary>
        DateTime LocalTime { get; }
    }

    /// <summary>重载恢复的宿主存储与作者保存目标相互独立。</summary>
    public interface IRecoveryStore
    {
        /// <summary>读取当前内容。</summary>
        string Read();
        /// <summary>写入指定内容。</summary>
        void Write(string snapshot);
    }

    /// <summary>播放只消费采样能力与时间范围，不持有具体预览资源或作者图。</summary>
    public interface ISequenceSampler
    {
        /// <summary>预览采样失败的通知。</summary>
        event Action Faulted;
        /// <summary>当前是否已载入序列。</summary>
        bool HasSequence { get; }
        /// <summary>当前播放头位置（秒）。</summary>
        float CurrentTime { get; set; }
        /// <summary>时间轴上的时长（秒）。</summary>
        float Length { get; }
        /// <summary>播放区间起点（秒）。</summary>
        float RangeMin { get; }
        /// <summary>播放区间终点（秒）。</summary>
        float RangeMax { get; }
        /// <summary>在指定时间更新预览。</summary>
        void Sample(float time);
        /// <summary>恢复到初始状态。</summary>
        void Reset();
    }
}
