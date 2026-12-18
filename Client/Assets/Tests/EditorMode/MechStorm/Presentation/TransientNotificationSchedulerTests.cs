using MechStorm.TransientNotifications.Core;
using NUnit.Framework;

namespace MechStorm.Presentation.Tests
{
    /// <summary>直接驱动纯调度器，不创建视图。</summary>
    public sealed class TransientNotificationSchedulerTests
    {
        /// <summary>中途所有活动项退场，待播消息仍保留入队时的批次身份。</summary>
        [Test]
        public void SequentialFeedKeepsBatchAcrossEmptyGap()
        {
            var scheduler = new TransientNotificationScheduler<int>(1, 2);
            scheduler.Enqueue(1, 1);
            Assert.IsTrue(scheduler.Changes[0].First);
            scheduler.Enqueue(2, 3);
            Assert.IsEmpty(scheduler.Changes);
            scheduler.Tick(1.5f);
            Assert.Zero(scheduler.Count);
            Assert.IsFalse(scheduler.IsIdle);
            scheduler.Tick(1);
            Assert.AreEqual(2, scheduler.Changes[0].Content);
            Assert.IsFalse(scheduler.Changes[0].First);
            Assert.AreEqual(.5f, scheduler.GetElapsedTime(0));
            Assert.AreEqual(2.5f, scheduler.GetRemainingTime(0));
        }

        /// <summary>后进入的短消息先退场，替补立即占用空位。</summary>
        [Test]
        public void StaggeredFeedReleasesFirstAvailableSlot()
        {
            var scheduler = new TransientNotificationScheduler<int>(2, .25f);
            scheduler.Enqueue(1, 5);
            scheduler.Enqueue(2, .5f);
            scheduler.Enqueue(3, 1);
            scheduler.Tick(1);
            var changes = scheduler.Changes;
            Assert.AreEqual(3, changes.Count);
            Assert.AreEqual((2, .25), (changes[0].Content, changes[0].Time));
            Assert.AreEqual((1, .75), (changes[1].RemovedIndex, changes[1].Time));
            Assert.AreEqual((3, .75), (changes[2].Content, changes[2].Time));
            Assert.AreEqual(1, scheduler.GetElapsedTime(0));
            Assert.AreEqual(.25f, scheduler.GetElapsedTime(1));
        }

        /// <summary>满载淘汰顺序独立于其他通道。</summary>
        [Test]
        public void LiveFeedDropsOldestWithoutBlockingOtherChannels()
        {
            var live = new TransientNotificationScheduler<int>(2, 0, TransientNotificationOverflowPolicy.DropOldest);
            var other = new TransientNotificationScheduler<int>(1, 0);
            other.Enqueue(7, 1);
            for (int i = 1; i <= 4; i++)
            {
                live.Enqueue(i, 1);
                if (i <= 2) continue;
                Assert.Zero(live.Changes[0].RemovedIndex);
                Assert.AreEqual(i, live.Changes[1].Content);
            }
            live.Tick(1);
            Assert.IsTrue(live.IsIdle);
            Assert.AreEqual(1, other.Count);
            Assert.Zero(other.Clock);
            other.Tick(1);
            Assert.IsTrue(other.IsIdle);
        }

        /// <summary>清空不能启动待播项。</summary>
        [Test]
        public void ClearStartsANewBatchImmediately()
        {
            var scheduler = new TransientNotificationScheduler<int>(2, 3);
            scheduler.Enqueue(1, 2);
            scheduler.Enqueue(2, 2);
            scheduler.Tick(1);
            scheduler.Clear();
            Assert.AreEqual(1, scheduler.Changes.Count);
            Assert.Zero(scheduler.Changes[0].RemovedIndex);
            scheduler.Enqueue(3, 2);
            Assert.Zero(scheduler.Clock);
            Assert.AreEqual(3, scheduler.Changes[0].Content);
            Assert.IsTrue(scheduler.Changes[0].First);
            scheduler.Tick(5);
            Assert.IsTrue(scheduler.IsIdle);
        }

        /// <summary>相同消息按槽位倒序移除，再开始下一批。</summary>
        [Test]
        public void SimultaneousExpiryPrecedesQueuedStart()
        {
            var scheduler = new TransientNotificationScheduler<string>(2, 0);
            scheduler.Enqueue("重复", 1);
            scheduler.Enqueue("重复", 1);
            scheduler.Enqueue("新项", 2);
            scheduler.Tick(1.5f);
            Assert.AreEqual(3, scheduler.Changes.Count);
            Assert.AreEqual(1, scheduler.Changes[0].RemovedIndex);
            Assert.Zero(scheduler.Changes[1].RemovedIndex);
            Assert.AreEqual("新项", scheduler.Changes[2].Content);
            Assert.AreEqual(.5f, scheduler.GetElapsedTime(0));
        }

        /// <summary>十进制拆步与一次跳转在相同帧入场。</summary>
        [TestCase(.1f, .2f)]
        [TestCase(.05f, .25f)]
        [TestCase(.01f, .29f)]
        [TestCase(0f, .3f)]
        public void DecimalBoundaryStartsOnTime(float first, float second)
        {
            var scheduler = new TransientNotificationScheduler<int>(2, .3f);
            scheduler.Enqueue(1, 1);
            scheduler.Enqueue(2, 1);
            scheduler.Tick(first);
            Assert.AreEqual(1, scheduler.Count);
            scheduler.Tick(second);
            Assert.AreEqual(2, scheduler.Count);
            Assert.AreEqual(2, scheduler.Changes[0].Content);
            Assert.AreEqual(.3, scheduler.Changes[0].Time, .000001);
        }

        /// <summary>长序列的结束点必须与实际释放最后一条的时刻一致。</summary>
        [TestCase(68, 3)]
        [TestCase(25, 1)]
        public void FinishAtMeasuredTime(int count, int capacity)
        {
            const float duration = 1.4200000762939453f;
            var scheduler = new TransientNotificationScheduler<int>(capacity, .3f);
            for (int i = 0; i < count; i++) scheduler.Enqueue(i, duration);
            double end = TransientNotificationScheduler<int>.CalculateBatchDuration(count, duration, capacity, .3f);
            scheduler.Tick(end - .001);
            Assert.AreEqual(1, scheduler.Count);
            scheduler.Tick(.001);
            Assert.IsTrue(scheduler.IsIdle);
        }
    }
}
