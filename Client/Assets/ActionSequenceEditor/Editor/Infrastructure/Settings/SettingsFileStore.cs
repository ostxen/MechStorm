using System;
using System.IO;
using ActionSequenceEditor.Application;
using UnityEngine;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>偏好文件由基础设施独占，写入失败不先改变共享偏好值。</summary>
    public sealed class SettingsFileStore : IPreferencesStore
    {
        /// <summary>读写所用的文件路径。</summary>
        private readonly string path;
        /// <summary>缓存的轨道列表宽度设置。</summary>
        private float margin = 180;
        /// <summary>写入偏好文件的数据结构。</summary>
        [Serializable]
        private sealed class Data
        {
            /// <summary>时间步长采用秒或帧的方式。</summary>
            public TimeStepMode TimeStepMode;
            /// <summary>按秒吸附时的间隔。</summary>
            public float SnapInterval = .1f;
            /// <summary>按帧计算时间步长的帧率。</summary>
            public int FrameRate = 30;
            /// <summary>自动保存间隔（秒）。</summary>
            public int AutoSaveSeconds;
            /// <summary>用户选择的默认保存目录。</summary>
            public string SavePath = "Assets/";
            /// <summary>滚轮是否优先缩放视口。</summary>
            public bool ScrollWheelZooms = true;
            /// <summary>是否启用时间吸附。</summary>
            public bool MagnetSnapping = true;
            /// <summary>轨道列表在时间轴左侧的宽度。</summary>
            public float TrackListLeftMargin = 180;
        }
        /// <summary>用读写所用的文件路径初始化 SettingsFileStore。</summary>
        public SettingsFileStore(string path) { this.path = path ?? throw new ArgumentNullException(nameof(path)); }
        /// <summary>读取当前内容。</summary>
        public EditorSettings Read()
        {
            var data = File.Exists(path) ? JsonUtility.FromJson<Data>(File.ReadAllText(path)) : new Data();
            if (data == null) throw new InvalidDataException("偏好内容为空。");
            var settings = new EditorSettings(data.TimeStepMode, data.SnapInterval, data.FrameRate,
                data.MagnetSnapping, data.ScrollWheelZooms, data.AutoSaveSeconds, data.SavePath);
            margin = data.TrackListLeftMargin;
            return settings;
        }
        /// <summary>写入指定内容。</summary>
        public void Write(EditorSettings settings)
        {
            var data = new Data
            {
                TimeStepMode = settings.TimeStepMode, SnapInterval = settings.SnapInterval, FrameRate = settings.FrameRate,
                AutoSaveSeconds = settings.AutoSaveIntervalSeconds, SavePath = settings.DefaultSaveDirectory, ScrollWheelZooms = settings.ScrollWheelZooms,
                MagnetSnapping = settings.MagnetSnapping, TrackListLeftMargin = margin
            };
            File.WriteAllText(path, JsonUtility.ToJson(data));
        }
        /// <summary>轨道列表在时间轴左侧的宽度。</summary>
        public float TrackListLeftMargin => margin;
        /// <summary>保存调整后的轨道列表宽度。</summary>
        public void WriteMargin(EditorSettings settings, float value)
        {
            var previous = margin;
            try { margin = value; Write(settings); }
            catch { margin = previous; throw; }
        }
    }
}
