using ActionSequenceEditor.Model;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>单独拥有预览实例与边界指针，取消和重入释放使旧求值立即失效。</summary>
    public sealed class SequencePreviewSession : IDisposable
    {
        /// <summary>创建所需实例的工厂。</summary>
        private readonly Func<Type, SequenceNodePreview> factory;
        /// <summary>此会话创建的节点预览实例。</summary>
        private readonly List<SequenceNodePreview> previews = new List<SequenceNodePreview>();
        /// <summary>按时间边界触发预览的指针。</summary>
        private List<IDirectableTimePointer> pointers;
        /// <summary>记录起始边界的时间指针。</summary>
        private readonly List<IDirectableTimePointer> starts = new List<IDirectableTimePointer>();
        /// <summary>区分不同运行周期的标识。</summary>
        private long generation;
        /// <summary>预览或对象是否已初始化。</summary>
        public bool IsInitialized { get; private set; }
        /// <summary>用值对应的实际类型和创建所需实例的工厂初始化 SequencePreviewSession。</summary>
        public SequencePreviewSession(Func<Type, SequenceNodePreview> factory) => this.factory = factory ?? throw new ArgumentNullException(nameof(factory));
        /// <summary>建立对象间的关联和初始状态。</summary>
        public void Initialize(ActionSequence sequence)
        {
            var version = generation + 1;
            Dispose();
            // 旧资源释放可以同步初始化新文档，后到的代次必须保留，不能合并两套指针。
            if (generation != version) throw new OperationCanceledException("预览初始化已被更新的会话取代。");
            if (sequence == null) return;
            pointers = new List<IDirectableTimePointer>();
            try
            {
                void Add(IDirectable target)
                {
                    var preview = factory(target.GetType());
                    if (generation != version)
                    {
                        // 工厂可能同步取消初始化；返回的新实例尚未进入所有权列表。
                        preview?.Dispose();
                        throw new OperationCanceledException("预览初始化已取消。");
                    }
                    if (preview == null) return;
                    previews.Add(preview); preview.SetTarget(target);
                    // 单个边界可能串联两个业务回调，第二个也必须重验资源代次。
                    Func<bool> active = () => generation == version;
                    var start = new StartTimePointer(preview, active);
                    pointers.Add(start); starts.Add(start); pointers.Add(new EndTimePointer(preview, active));
                }
                foreach (var track in sequence.AllTracks.Reverse())
                {
                    if (!track.IsActive) continue;
                    Add(track); foreach (var clip in track.Clips) Add(clip);
                }
                pointers = pointers.OrderBy(pointer => pointer.time).ToList(); IsInitialized = true;
            }
            catch { if (generation == version) Dispose(); throw; }
        }
        /// <summary>在指定时间更新预览。</summary>
        public void Sample(float currentTime, float previousTime, bool isApplicationPlaying)
        {
            if (!IsInitialized) return;
            var version = generation;
            var activePointers = pointers;
            var activeStarts = starts.ToArray();
            try
            {
                if (!isApplicationPlaying || currentTime > previousTime)
                    foreach (var pointer in activePointers)
                    {
                        if (generation != version) return;
                        pointer.TriggerForward(currentTime, previousTime);
                    }
                if (!isApplicationPlaying || currentTime < previousTime)
                    for (var i = activePointers.Count - 1; i >= 0; i--)
                    {
                        if (generation != version) return;
                        activePointers[i].TriggerBackward(currentTime, previousTime);
                    }
                foreach (var pointer in activeStarts)
                {
                    if (generation != version) return;
                    pointer.Update(currentTime, previousTime);
                }
            }
            catch { if (generation == version) Dispose(); throw; }
        }
        /// <summary>解除绑定并释放本实例持有的资源。</summary>
        public void Dispose()
        {
            // 先清所有权再调用业务释放，重复或重入不能释放两次。
            generation++;
            var owned = previews.ToArray(); previews.Clear(); pointers = null; starts.Clear(); IsInitialized = false;
            foreach (var preview in owned)
            {
                try { preview.Dispose(); } catch (Exception error) { UnityEngine.Debug.LogException(error); }
            }
        }
    }
}
