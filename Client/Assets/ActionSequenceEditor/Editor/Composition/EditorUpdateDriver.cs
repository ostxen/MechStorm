using System;
using ActionSequenceEditor.Application;

namespace ActionSequenceEditor.Composition
{
    /// <summary>单一宿主时钟协调共享保存、播放和逐窗更新，不持有具体窗口。</summary>
    public sealed class EditorUpdateDriver
    {
        /// <summary>按间隔保存文档的调度器。</summary>
        private readonly SequenceAutoSave autoSave;
        /// <summary>控制预览播放的入口。</summary>
        private readonly SequencePlayback playback;
        /// <summary>提供编辑器时间的时钟。</summary>
        private readonly IEditorClock clock;
        /// <summary>已绑定的编辑器视图。</summary>
        private readonly EditorViewRegistry views;
        /// <summary>当前编辑器偏好设置。</summary>
        private readonly SettingsSession settings;
        /// <summary>报告更新过程中异常的回调。</summary>
        private readonly Action<Exception> failed;
        /// <summary>用按间隔保存文档的调度器和控制预览播放的入口初始化 EditorUpdateDriver。</summary>
        public EditorUpdateDriver(SequenceAutoSave autoSave, SequencePlayback playback, IEditorClock clock,
            EditorViewRegistry views, SettingsSession settings, Action<Exception> failed)
        {
            this.autoSave = autoSave ?? throw new ArgumentNullException(nameof(autoSave));
            this.playback = playback ?? throw new ArgumentNullException(nameof(playback));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            this.views = views ?? throw new ArgumentNullException(nameof(views));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.failed = failed ?? throw new ArgumentNullException(nameof(failed));
        }

        /// <summary>自动保存的文件错误不打断播放；采样故障由采样器通知播放时钟。</summary>
        public void Tick()
        {
            if (views.Count == 0) return;
            var result = autoSave.Tick(settings.Current.AutoSaveIntervalSeconds);
            if (result.HasValue && !result.Value.Succeeded) failed(result.Value.Exception);
            if (playback.Update(clock.PlaybackTime, clock.TimeScale)) views.Repaint();
            views.Tick(failed);
        }
    }
}
