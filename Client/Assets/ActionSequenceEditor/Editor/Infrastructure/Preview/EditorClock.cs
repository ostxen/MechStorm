using System;
using ActionSequenceEditor.Application;
using UnityEditor;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>读取当前 Editor 的单调时钟，不自行注册更新回调。</summary>
    public sealed class EditorClock : IEditorClock
    {
        /// <summary>用于计算时间间隔的时钟读数。</summary>
        public double Now => EditorApplication.timeSinceStartup;
        /// <summary>推进播放时使用的时钟读数。</summary>
        public float PlaybackTime => UnityEngine.Time.realtimeSinceStartup;
        /// <summary>播放采用的时间倍率。</summary>
        public float TimeScale => UnityEngine.Time.timeScale;
        /// <summary>用于显示保存时间的本地时刻。</summary>
        public DateTime LocalTime => DateTime.Now;
    }
}
