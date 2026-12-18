using System;
using System.Collections.Generic;

namespace MechStorm.TransientNotifications.Core
{
    /// <summary>容量满时等待空位或淘汰最早开始的消息。</summary>
    public enum TransientNotificationOverflowPolicy { Wait, DropOldest }

    /// <summary>单通道时间线，不持有视图，也不在推进中调用外部代码。</summary>
    public sealed class TransientNotificationScheduler<TContent>
    {
        /// <summary>开始项追加到末尾；结束索引相对于应用此前所有变化后的列表。</summary>
        public readonly struct Change
        {
            /// <summary>实际发生时间，跳帧不能用最终帧时间替代。</summary>
            public readonly double Time;
            /// <summary>非负表示结束；负值表示开始。</summary>
            public readonly int RemovedIndex;
            /// <summary>仅开始时携带消息。</summary>
            public readonly TContent Content;
            /// <summary>入队时是否开启新的一串。</summary>
            public readonly bool First;
            /// <summary>由调度器按实际发生顺序生成。</summary>
            internal Change(double time, int removedIndex, TContent content, bool first)
            {
                Time = time;
                RemovedIndex = removedIndex;
                Content = content;
                First = first;
            }
        }

        /// <summary>单精度帧步累加和直接跳转使用同一微秒边界。</summary>
        private const double Epsilon = .000001;
        /// <summary>首条身份不会因等待期间的空档改变。</summary>
        private readonly Queue<(TContent content, float duration, bool first)> _pending = new();
        /// <summary>按开始顺序排列，不假定结束顺序。</summary>
        private readonly List<(double start, double end)> _active = new();
        /// <summary>每次操作复用，避免逐帧创建事件对象。</summary>
        private readonly List<Change> _changes = new();
        /// <summary>同一时间的容量。</summary>
        private readonly int _capacity;
        /// <summary>两次开始之间的最小间隔。</summary>
        private readonly float _interval;
        /// <summary>容量不足时的策略。</summary>
        private readonly TransientNotificationOverflowPolicy _overflow;
        /// <summary>最早允许下一条开始的时刻。</summary>
        private double _next;

        /// <summary>容量一且等待表示串行；间隔零允许同一时刻多条开始。</summary>
        public TransientNotificationScheduler(int capacity, float interval, TransientNotificationOverflowPolicy overflow = TransientNotificationOverflowPolicy.Wait)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (!(interval >= 0) || float.IsInfinity(interval)) throw new ArgumentOutOfRangeException(nameof(interval));
            _capacity = capacity;
            _interval = interval;
            _overflow = overflow;
        }

        /// <summary>不含等待项。</summary>
        public int Count => _active.Count;
        /// <summary>当前通道时间。</summary>
        public double Clock { get; private set; }
        /// <summary>没有待播或活动消息。</summary>
        public bool IsIdle => Count == 0 && _pending.Count == 0;
        /// <summary>最近一次操作的结果，仅有效至下一次操作。</summary>
        public IReadOnlyList<Change> Changes => _changes;
        /// <summary>已经过的时间。</summary>
        public float GetElapsedTime(int index) => (float)(Clock - _active[index].start);
        /// <summary>剩余时间。</summary>
        public float GetRemainingTime(int index) => (float)(_active[index].end - Clock);

        /// <summary>提交消息，有空位且已到时间时立即开始。</summary>
        public void Enqueue(TContent content, float duration)
        {
            if (!(duration > 0) || float.IsInfinity(duration)) throw new ArgumentOutOfRangeException(nameof(duration));
            _changes.Clear();
            _pending.Enqueue((content, duration, IsIdle));
            StartReadyNotifications();
        }

        /// <summary>同一时刻先结束后开始，淘汰策略也遵守间隔。</summary>
        private void StartReadyNotifications()
        {
            while (_pending.Count > 0 && _next <= Clock + Epsilon)
            {
                if (Count == _capacity)
                {
                    if (_overflow == TransientNotificationOverflowPolicy.Wait) break;
                    Remove(0);
                }
                var (content, duration, first) = _pending.Dequeue();
                _active.Add((Clock, Clock + duration));
                _next = Clock + _interval;
                _changes.Add(new Change(Clock, -1, content, first));
            }
        }

        /// <summary>只跨越真实的开始和结束点，不按模拟帧率细分。</summary>
        public void Tick(double delta)
        {
            if (!(delta >= 0) || double.IsInfinity(delta)) throw new ArgumentOutOfRangeException(nameof(delta));
            _changes.Clear();
            if (IsIdle && Clock >= _next) return;
            double target = Clock + delta;
            while (Clock < target) Step(target);
        }

        /// <summary>批次估时与实际推进共用同一套事件选择和容量规则。</summary>
        private void Step(double limit)
        {
            double next = limit;
            for (int i = 0; i < Count; i++) next = Math.Min(next, _active[i].end);
            if (_pending.Count > 0 && (Count < _capacity || _overflow == TransientNotificationOverflowPolicy.DropOldest))
                next = Math.Min(next, _next);
            Clock = next;
            for (int i = Count - 1; i >= 0; i--)
                if (_active[i].end <= Clock + Epsilon) Remove(i);
            StartReadyNotifications();
        }

        /// <summary>预演同一时刻入队的等长消息，不依赖显示对象或推导公式。</summary>
        public static double CalculateBatchDuration(int count, float duration, int capacity, float interval, TransientNotificationOverflowPolicy overflow = TransientNotificationOverflowPolicy.Wait)
        {
            var timeline = new TransientNotificationScheduler<TContent>(capacity, interval, overflow);
            for (int i = 0; i < count; i++) timeline.Enqueue(default, duration);
            while (!timeline.IsIdle) timeline.Step(double.PositiveInfinity);
            return timeline.Clock;
        }

        /// <summary>结束位置按当时的活动顺序记录。</summary>
        private void Remove(int index)
        {
            _active.RemoveAt(index);
            _changes.Add(new Change(Clock, index, default, false));
        }

        /// <summary>待播项直接丢弃，活动项生成结束记录。</summary>
        public void Clear()
        {
            _changes.Clear();
            _pending.Clear();
            while (Count > 0) Remove(Count - 1);
            Clock = _next = 0;
        }
    }
}
