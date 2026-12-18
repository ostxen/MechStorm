using MechStorm.TransientNotifications.Core;
using MechStorm.TransientNotifications.Presentation;
using System.Collections.Generic;
using NUnit.Framework;

namespace MechStorm.Presentation.Tests
{
    /// <summary>验证消息实例绑定和堆叠布局。</summary>
    public sealed class TransientNotificationPresenterTests
    {
        /// <summary>同一消息可重复绑定；每次开始和结束必须对应到唯一实例。</summary>
        private sealed class BindingFeed : TransientNotificationPresenter<string, int>
        {
            /// <summary>模拟实例标识。</summary>
            private int _next;
            /// <summary>按回收顺序记录实例。</summary>
            public readonly List<int> Released = new();
            /// <summary>首帧采样验证绑定与时间索引同步。</summary>
            public float LastAge;

            /// <summary>两条并发，满载等待。</summary>
            public BindingFeed() : base(2, 0) { }
            /// <summary>每次绑定获得独立标识。</summary>
            protected override int BindEntry(string content, bool first) => ++_next;
            /// <summary>采样最新项。</summary>
            protected override void Sample() => LastAge = GetElapsedTime(Count - 1);
            /// <summary>记录回收实例。</summary>
            protected override void ReleaseEntry(int item) => Released.Add(item);
        }

        /// <summary>中途补入和清空时，待播项不生成实例，旧项只回收一次。</summary>
        [Test]
        public void RepeatedMessagesBindAndReleaseByActiveSlot()
        {
            var feed = new BindingFeed();
            foreach (int lifetime in new[] { 5, 1, 3, 4 }) feed.Enqueue("重复", lifetime);
            feed.Tick(.5f);
            Assert.AreEqual(.5f, feed.LastAge);
            feed.Tick(.5f);
            Assert.Zero(feed.LastAge);
            Assert.AreEqual(1, feed[0]);
            Assert.AreEqual(3, feed[1]);
            feed.Clear();
            CollectionAssert.AreEqual(new[] { 2, 3, 1 }, feed.Released);
            feed.Enqueue("下一串", 1);
            Assert.AreEqual(4, feed[0]);
        }

        /// <summary>记录每条消息的纵向位置，负编号表示双倍行高。</summary>
        private sealed class StackFeed : StackedTransientNotificationPresenter<int, int>
        {
            /// <summary>当前画面中的消息及其偏移。</summary>
            public readonly Dictionary<int, float> Offsets = new();

            /// <summary>固定三条容量，移动时间独立于入场间隔。</summary>
            public StackFeed(TransientNotificationStackDirection direction, float seconds = 1, TransientNotificationOverflowPolicy overflow = TransientNotificationOverflowPolicy.Wait)
                : base(3, 0, direction, 30, seconds, overflow) { }

            /// <summary>编号直接作为显示项。</summary>
            protected override int AcquireView(int content, bool first)
            {
                Created.Add(content);
                return content;
            }
            /// <summary>区分实际绑定与调度跨过的消息。</summary>
            public readonly List<int> Created = new();
            /// <summary>画面提交次数。</summary>
            public int Samples;
            /// <summary>双倍行高用于验证异高消息让位。</summary>
            protected override float GetRowSpacing(int item) => item < 0 ? 60 : base.GetRowSpacing(item);
            /// <summary>保留采样结果。</summary>
            protected override void ApplyViewState(int item, int index, float offset)
            {
                Samples++;
                Offsets[item] = offset;
            }
            /// <summary>不保留退场项。</summary>
            protected override void ReleaseView(int item) => Offsets.Remove(item);
        }

        /// <summary>让位未完成时再次入场，从原位置继续移动。</summary>
        [TestCase(TransientNotificationStackDirection.Up, 1)]
        [TestCase(TransientNotificationStackDirection.Down, -1)]
        public void InterruptedStackKeepsCurrentPosition(TransientNotificationStackDirection direction, int sign)
        {
            var feed = new StackFeed(direction);
            feed.Enqueue(1, 5);
            feed.Enqueue(2, 5);
            feed.Tick(.5f);
            Assert.AreEqual(15 * sign, feed.Offsets[1]);
            feed.Enqueue(-3, 5);
            Assert.AreEqual(15 * sign, feed.Offsets[1]);
            feed.Tick(.5f);
            Assert.AreEqual(52.5f * sign, feed.Offsets[1]);
            Assert.AreEqual(30 * sign, feed.Offsets[2]);
            feed.Tick(.5f);
            Assert.AreEqual(90 * sign, feed.Offsets[1]);
            Assert.AreEqual(60 * sign, feed.Offsets[2]);
            Assert.Zero(feed.Offsets[-3]);
        }

        /// <summary>中间条提前消失且无待播时，大步跳转和逐帧补位一致。</summary>
        [TestCase(1)]
        [TestCase(20)]
        public void ShortMiddleRowClosesGapEvenWithoutPending(int steps)
        {
            var feed = new StackFeed(TransientNotificationStackDirection.Up);
            feed.Enqueue(1, 6);
            feed.Enqueue(2, 2);
            feed.Enqueue(3, 5);
            for (int i = 0; i < steps; i++) feed.Tick(2.5f / steps);
            Assert.AreEqual(2, feed.Count);
            Assert.AreEqual(45, feed.Offsets[1]);
            Assert.Zero(feed.Offsets[3]);
            feed.Tick(.5f);
            Assert.AreEqual(30, feed.Offsets[1]);
        }

        /// <summary>同帧挤出最旧消息，避免调试文字叠在原点。</summary>
        [Test]
        public void InstantDownwardStackRecyclesWithoutGaps()
        {
            var feed = new StackFeed(TransientNotificationStackDirection.Down, 0, TransientNotificationOverflowPolicy.DropOldest);
            for (int i = 1; i <= 8; i++) feed.Enqueue(i, 5);
            Assert.AreEqual(3, feed.Offsets.Count);
            Assert.AreEqual(-60, feed.Offsets[6]);
            Assert.AreEqual(-30, feed.Offsets[7]);
            Assert.Zero(feed.Offsets[8]);
            feed.Clear();
            feed.Enqueue(6, 2);
            Assert.Zero(feed.Offsets[6]);
        }

        /// <summary>一次跨越多条寿命时不创建已结束的控件，也不重复提交中间帧。</summary>
        [Test]
        public void SeekOnlyBindsAndSamplesSurvivors()
        {
            var feed = new StackFeed(TransientNotificationStackDirection.Up);
            for (int i = 1; i <= 9; i++) feed.Enqueue(i, 1);
            feed.Created.Clear();
            feed.Samples = 0;
            feed.Tick(2.5f);
            CollectionAssert.AreEqual(new[] { 7, 8, 9 }, feed.Created);
            Assert.AreEqual(3, feed.Samples);
            Assert.AreEqual(30, feed.Offsets[7]);
            Assert.AreEqual(15, feed.Offsets[8]);
            Assert.Zero(feed.Offsets[9]);
        }

        /// <summary>单条布局运算不依赖消息、控件和引擎时钟。</summary>
        [Test]
        public void LayoutRetargetsWithoutJumping()
        {
            var layout = new TransientNotificationStackMotion();
            layout.MoveTo(52, 1, .16f);
            Assert.AreEqual(26, layout.EvaluateOffset(1.08), .001);
            layout.MoveTo(0, 1.08, .16f);
            Assert.AreEqual(13, layout.EvaluateOffset(1.16), .001);
            Assert.Zero(layout.EvaluateOffset(1.25));
        }
    }
}
