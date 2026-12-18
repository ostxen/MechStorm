using MechStorm.TransientNotifications.Core;
using System.Collections.Generic;

namespace MechStorm.TransientNotifications.Presentation
{
    /// <summary>消费已完成的调度结果，显示实例的所有权仍属于窗口。</summary>
    public abstract class TransientNotificationPresenter<TContent, TView>
    {
        /// <summary>每个通道独立推进。</summary>
        private readonly TransientNotificationScheduler<TContent> _scheduler;
        /// <summary>与调度结果同序，重复内容不合并。</summary>
        private readonly List<TView> _views = new();

        /// <summary>按通道配置创建独立调度器。</summary>
        protected TransientNotificationPresenter(int capacity, float interval, TransientNotificationOverflowPolicy overflow = TransientNotificationOverflowPolicy.Wait)
        {
            _scheduler = new TransientNotificationScheduler<TContent>(capacity, interval, overflow);
        }

        /// <summary>当前显示实例数。</summary>
        public int Count => _views.Count;
        /// <summary>待播与活动消息均已结束。</summary>
        public bool IsIdle => _scheduler.IsIdle;
        /// <summary>从旧到新访问显示项。</summary>
        public TView this[int index] => _views[index];
        /// <summary>最终画面的时间。</summary>
        protected double Clock => _scheduler.Clock;
        /// <summary>仅在最终画面提交时按活动索引取时间。</summary>
        protected float GetElapsedTime(int index) => _scheduler.GetElapsedTime(index);
        /// <summary>当前消息距离结束的时间。</summary>
        protected float GetRemainingTime(int index) => _scheduler.GetRemainingTime(index);

        /// <summary>等待期间不创建实例，入场立即提交首帧。</summary>
        public void Enqueue(TContent content, float duration)
        {
            _scheduler.Enqueue(content, duration);
            if (_scheduler.Changes.Count > 0) Present();
        }

        /// <summary>中间时刻只改变显示项与布局目标，末帧统一采样。</summary>
        public void Tick(double delta)
        {
            _scheduler.Tick(delta);
            Present();
        }

        /// <summary>同刻退场和入场合并为一次布局变化。</summary>
        private void Present()
        {
            var changes = _scheduler.Changes;
            for (int i = 0; i < changes.Count; i++)
            {
                var change = changes[i];
                if (change.RemovedIndex < 0) _views.Add(BindEntry(change.Content, change.First));
                else Release(change.RemovedIndex);
                if (Count > 0 && (i + 1 == changes.Count || changes[i + 1].Time != change.Time))
                    LayoutChanged(change.Time);
            }
            if (Count > 0) Sample();
        }

        /// <summary>先解除绑定，实例可在同一批次内复用。</summary>
        private void Release(int index)
        {
            var view = _views[index];
            _views.RemoveAt(index);
            ReleaseEntry(view);
        }

        /// <summary>清空时不再计算中途布局。</summary>
        public void Clear()
        {
            _scheduler.Clear();
            while (Count > 0) Release(Count - 1);
        }

        /// <summary>布局只接收发生变化的时刻，不写入最终画面。</summary>
        protected virtual void LayoutChanged(double time) { }
        /// <summary>为新消息取得初始显示状态。</summary>
        protected abstract TView BindEntry(TContent content, bool first);
        /// <summary>每次推进仅提交一次最终画面。</summary>
        protected abstract void Sample();
        /// <summary>归还显示实例。</summary>
        protected abstract void ReleaseEntry(TView view);
    }
}
