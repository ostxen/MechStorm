using ActionSequenceEditor.Application;
using ActionSequenceEditor.Presentation;

namespace ActionSequenceEditor.Composition
{
    /// <summary>播放组合根只连接具体采样、时钟和设置，不处理播放决策。</summary>
    public static class PlaybackComposition
    {
        /// <summary>创建调用方所需的实例。</summary>
        public static PlaybackPresenter Create(SequencePlayback playback, ISequenceSampler sampler, IEditorClock clock, SettingsSession settings)
            => new PlaybackPresenter(new ActionSequenceEditor.Infrastructure.PlaybackControlAdapter(playback, sampler, clock, settings, () => !UnityEngine.Application.isPlaying));
    }
}
