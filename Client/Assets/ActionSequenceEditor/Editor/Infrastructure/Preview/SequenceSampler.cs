using ActionSequenceEditor.Model;
using System;
using ActionSequenceEditor.Application;
using UnityEngine;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>持有当前采样时间及唯一预览会话，重入Reset使旧采样结果失效。</summary>
    public sealed class SequenceSampler : ISequenceSampler, IDisposable
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SequenceSession session;
        /// <summary>获取当前编辑序列的回调。</summary>
        private readonly Func<ActionSequence> getSequence;
        /// <summary>当前序列的预览会话。</summary>
        private readonly SequencePreviewSession preview;
        /// <summary>当前采样时间（秒）。</summary>
        private float currentTime;
        /// <summary>区分不同运行周期的标识。</summary>
        private long generation;
        /// <summary>预览采样失败的通知。</summary>
        public event Action Faulted;
        /// <summary>前一次采样的时间（秒）。</summary>
        public float PreviousTime { get; private set; }
        /// <summary>预览或对象是否已初始化。</summary>
        public bool IsInitialized => preview.IsInitialized;
        /// <summary>用获取当前编辑序列的回调和值对应的实际类型初始化 SequenceSampler。</summary>
        public SequenceSampler(Func<ActionSequence> getSequence, Func<Type, SequenceNodePreview> factory = null, SequenceSession session = null)
        {
            this.getSequence = getSequence ?? throw new ArgumentNullException(nameof(getSequence));
            preview = new SequencePreviewSession(factory ?? ActionSequenceEditorTypeCatalog.CreatePreview);
            this.session = session;
            if (session != null) session.ContentChanged += Reset;
        }
        /// <summary>解除绑定并释放本实例持有的资源。</summary>
        public void Dispose() { if (session != null) session.ContentChanged -= Reset; Reset(); }
        /// <summary>当前操作关联的序列。</summary>
        private ActionSequence Sequence => getSequence();
        /// <summary>当前是否已载入序列。</summary>
        public bool HasSequence => Sequence != null;
        /// <summary>播放区间起点（秒）。</summary>
        public float RangeMin => Sequence?.RangeMin ?? 0;
        /// <summary>播放区间终点（秒）。</summary>
        public float RangeMax => Sequence?.RangeMax ?? 0;
        /// <summary>当前播放头位置（秒）。</summary>
        public float CurrentTime { get => currentTime; set => currentTime = Mathf.Clamp(value, 0, Length); }
        /// <summary>时间轴上的时长（秒）。</summary>
        public float Length => Sequence?.Length ?? 0;
        /// <summary>恢复到初始状态。</summary>
        public void Reset() { generation++; PreviousTime = 0; preview.Dispose(); }
        /// <summary>在指定时间更新预览。</summary>
        public void Sample() => Sample(currentTime);
        /// <summary>在指定时间更新预览。</summary>
        public void Sample(float time)
        {
            if (Sequence == null) { Reset(); return; }
            CurrentTime = time;
            if (IsInitialized && (currentTime == 0 || currentTime == Length) && PreviousTime == currentTime) return;
            var version = generation;
            try
            {
                if (!IsInitialized) InitializePreview();
                preview.Sample(currentTime, PreviousTime, UnityEngine.Application.isPlaying);
                if (generation == version) PreviousTime = currentTime;
            }
            catch { if (generation == version) { Reset(); Faulted?.Invoke(); } throw; }
        }
        /// <summary>为当前序列构建预览。</summary>
        public void InitializePreview() { PreviousTime = 0; preview.Initialize(Sequence); }
    }
}