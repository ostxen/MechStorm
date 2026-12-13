using System;
using TEngine.Extensions.PlayableAnimation;
using UnityEngine;

namespace TEngine.Extensions.Editor.Animation
{
    /// <summary>由外部时间轴定位的单片段预览，不持有独立播放时钟。</summary>
    public sealed class SampledClipPreview : IDisposable
    {
        /// <summary>持有原生预览副本与手动采样图。</summary>
        private readonly ClipPreviewSession _session;

        /// <summary>仅供装配预览外观的副本。</summary>
        public Animator Animator => _session.Animator;

        /// <summary>从指定模型创建非循环的隔离预览。</summary>
        public SampledClipPreview(Animator source, AnimationClip clip)
        {
            _session = new ClipPreviewSession(source, clip);
            var transition = new AnimationClipConfig(clip, new AnimationPlaybackDefaults { Speed = 1f, WrapMode = WrapMode.Once });
            try { _session.Configure(transition, null, null, null, 0, 0); }
            catch { _session.Dispose(); throw; }
        }

        /// <summary>按片段局部秒数采样。</summary>
        public void Seek(float time) => _session.Seek(time);

        /// <summary>绘制模型并处理视角输入。</summary>
        public void Draw(Rect rect) => _session.Draw(rect, true);

        /// <summary>恢复初始视角。</summary>
        public void ResetView() => _session.ResetView();

        /// <summary>释放预览图与模型副本。</summary>
        public void Dispose() => _session.Dispose();
    }
}
