using System;

namespace ActionSequenceEditor.Application
{
    /// <summary>时间步长采用秒或帧的方式。</summary>
    public enum TimeStepMode { Seconds, Frames }

    /// <summary>表达编辑偏好的不可变值，不持有文档或窗口状态。</summary>
    public sealed class EditorSettings : IEquatable<EditorSettings>
    {
        /// <summary>时间步长采用秒或帧的方式。</summary>
        public TimeStepMode TimeStepMode { get; }
        /// <summary>按秒吸附时的间隔。</summary>
        public float SnapInterval { get; }
        /// <summary>按帧计算时间步长的帧率。</summary>
        public int FrameRate { get; }
        /// <summary>是否启用时间吸附。</summary>
        public bool MagnetSnapping { get; }
        /// <summary>滚轮是否优先缩放视口。</summary>
        public bool ScrollWheelZooms { get; }
        /// <summary>自动保存的检查间隔（秒）。</summary>
        public int AutoSaveIntervalSeconds { get; }
        /// <summary>新建或保存时首选的目录。</summary>
        public string DefaultSaveDirectory { get; }
        /// <summary>当前设置对应的时间步长（秒）。</summary>
        public float TimeStep => TimeStepMode == TimeStepMode.Frames ? 1f / FrameRate : SnapInterval;

        /// <summary>用时间步长采用秒或帧的方式和按秒吸附时的间隔初始化 EditorSettings。</summary>
        public EditorSettings(TimeStepMode timeStepMode, float snapInterval, int frameRate,
            bool magnetSnapping, bool scrollWheelZooms, int autoSaveIntervalSeconds, string defaultSaveDirectory)
        {
            if (!Enum.IsDefined(typeof(TimeStepMode), timeStepMode)) throw new ArgumentOutOfRangeException(nameof(timeStepMode));
            if (float.IsNaN(snapInterval) || float.IsInfinity(snapInterval) || snapInterval < .001f)
                throw new ArgumentOutOfRangeException(nameof(snapInterval));
            if (frameRate <= 0) throw new ArgumentOutOfRangeException(nameof(frameRate));
            if (autoSaveIntervalSeconds != 0 && (autoSaveIntervalSeconds < 5 || autoSaveIntervalSeconds > 120))
                throw new ArgumentOutOfRangeException(nameof(autoSaveIntervalSeconds));
            if (string.IsNullOrWhiteSpace(defaultSaveDirectory)) throw new ArgumentException("保存目录不能为空。", nameof(defaultSaveDirectory));
            TimeStepMode = timeStepMode; SnapInterval = snapInterval; FrameRate = frameRate;
            MagnetSnapping = magnetSnapping; ScrollWheelZooms = scrollWheelZooms;
            AutoSaveIntervalSeconds = autoSaveIntervalSeconds; DefaultSaveDirectory = defaultSaveDirectory;
        }

        /// <summary>判断两者是否代表同一个值。</summary>
        public bool Equals(EditorSettings other) => other != null && TimeStepMode == other.TimeStepMode
            && SnapInterval.Equals(other.SnapInterval) && FrameRate == other.FrameRate
            && MagnetSnapping == other.MagnetSnapping && ScrollWheelZooms == other.ScrollWheelZooms
            && AutoSaveIntervalSeconds == other.AutoSaveIntervalSeconds && DefaultSaveDirectory == other.DefaultSaveDirectory;
        /// <summary>判断两者是否代表同一个值。</summary>
        public override bool Equals(object obj) => Equals(obj as EditorSettings);
        /// <summary>为相等性比较生成一致的哈希值。</summary>
        public override int GetHashCode() => HashCode.Combine(TimeStepMode, SnapInterval, FrameRate,
            MagnetSnapping, ScrollWheelZooms, AutoSaveIntervalSeconds, DefaultSaveDirectory);
    }
}
