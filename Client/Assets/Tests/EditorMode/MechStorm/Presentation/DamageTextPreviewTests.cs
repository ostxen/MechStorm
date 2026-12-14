using System.Collections;
using System.Collections.Generic;
using MechStorm.DamageText.Editor;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Record = MechStorm.DamageText.Editor.DamageTextPlayback.Record;

namespace MechStorm.Presentation.Tests
{
    public sealed class DamageTextPreviewTests
    {
        private DamageTextPreviewWindow _window;
        private int _scenes;

        [SetUp]
        public void Open()
        {
            _scenes = EditorSceneManager.previewSceneCount;
            _window = ScriptableObject.CreateInstance<DamageTextPreviewWindow>();
            _window.ShowUtility();
            _window.PlayRange();
            _window.SetPaused(true);
        }

        [TearDown]
        public void Close()
        {
            var texture = _window.Preview;
            _window.Close();
            Assert.IsFalse(texture);
            Assert.AreEqual(_scenes, EditorSceneManager.previewSceneCount);
        }

        [UnityTest]
        public IEnumerator WindowDrawsPausesResumesAndClears()
        {
            yield return null;
            yield return null;
            var playback = _window.Playback;
            Assert.AreEqual(9, playback.Generated);
            Assert.AreEqual(13500, playback.Total);
            Assert.IsTrue(HasBrightPixels());
            Assert.IsTrue(HasBrightPixels(740, 960), "预览右侧应显示汇总");
            _window.SetPaused(false);
            double deadline = UnityEditor.EditorApplication.timeSinceStartup + 8;
            while ((playback.Running || playback.ShowingSummary) && UnityEditor.EditorApplication.timeSinceStartup < deadline) yield return null;
            Assert.IsFalse(playback.Running);
            Assert.IsFalse(playback.ShowingSummary);
            Assert.AreEqual(126, playback.Generated);
            Assert.AreEqual(189000, playback.Total);
            Assert.AreEqual(126, playback.Retired);
            Assert.IsFalse(HasBrightPixels());
            _window.PlayRange();
            _window.ClearPreview();
            Assert.IsNull(_window.Playback);
            Assert.IsFalse(HasBrightPixels());
        }

        private bool HasBrightPixels(int left = 0, int right = 960)
        {
            var previous = RenderTexture.active;
            var pixels = new Texture2D(960, 540, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = _window.Preview;
                pixels.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                var colors = pixels.GetPixels32();
                for (int i = 0; i < colors.Length; i++)
                    if (i % 960 >= left && i % 960 < right && colors[i].r > 160) return true;
                return false;
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(pixels);
            }
        }

        [Test]
        public void SummaryDoesNotLeakAcrossActionsOrAccelerateFinalHold()
        {
            var p = _window.Playback;
            p.Start(new[] { new Record(0, 0, 0, 0) }, 1, 0, 0);
            Assert.AreEqual(1, p.Generated);
            Assert.IsFalse(p.ShowingSummary);
            var hits = new[] { 32, 28, 35, 31, 29, 34 };
            var sums = new[] { 32, 60, 95, 126, 155, 189 };
            var records = new List<Record>();
            for (int i = 0; i < hits.Length; i++) records.Add(new Record(i, i + 1, 0, hits[i]));
            p.Start(records, 1, 0.75, 0);
            Assert.AreEqual(0, p.Total);
            Assert.IsFalse(p.ShowingSummary);
            for (int i = 0; i < hits.Length; i++)
            {
                p.Advance(0.25, 3);
                Assert.AreEqual(sums[i], p.Total);
                Assert.AreEqual(i + 1, p.Combo);
                Assert.IsTrue(p.ShowingSummary);
            }
            p.Advance(1.19, 3);
            Assert.AreEqual(0, p.Active);
            Assert.IsTrue(p.ShowingSummary);
            p.Advance(0.27, 3);
            Assert.IsFalse(p.ShowingSummary);
            Assert.AreEqual(189, p.Total);
            p.Start(new[] { new Record(0, 0, 0, 150), new Record(1, 0, 1, 120), new Record(2, 0, 2, 180) }, 3, 0, 0);
            Assert.AreEqual(450, p.Total);
            Assert.AreEqual(3, p.Combo);
            p.Clear();
            Assert.IsFalse(p.ShowingSummary);
        }

        [Test]
        public void SameTargetDistinctRecordsAndEarlyExit()
        {
            var p = _window.Playback;
            var records = new[] { new Record(1, 0, 0, 32), new Record(1, 0, 0, 32), new Record(2, 0, 0, 32),
                new Record(3, 0, 1, 0), new Record(4, 1, 1, 28), new Record(1, 2, 0, 32) };
            p.Start(records, 2, 0.5, 2);
            Assert.AreEqual(3, p.Generated);
            Assert.AreEqual(2, p.Combo);
            Assert.AreEqual(64, p.Total);
            p.Advance(1.1);
            Assert.AreEqual(1, p.Active);
            Assert.AreEqual(3, p.Retired);
            Assert.AreEqual(2, p.Duplicates);
            Assert.AreEqual(3, p.Combo);
            Assert.AreEqual(92, p.Total);
            p.Clear();
            p.Advance(3);
            Assert.AreEqual(0, p.Total);
            Assert.AreEqual(0, p.Generated);
            p.Start(records, 2, 0, 0);
            Assert.AreEqual(4, p.Active);
            Assert.AreEqual(92, p.Total);
        }

        [Test]
        public void ReplaysAllSpeedAndBurstPresets()
        {
            var p = _window.Playback;
            foreach (int targets in new[] { 1, 5, 9, 25 })
            {
                var records = new List<Record>();
                for (int hit = 0; hit < 14; hit++)
                    for (int target = 0; target < targets; target++)
                        records.Add(new Record(records.Count, hit, target, 10));
                foreach (int speed in new[] { 1, 2, 3 })
                {
                    p.Start(records, targets, 0.08, 3);
                    for (int i = 0; i < 40; i++) p.Advance(0.05, speed);
                    Assert.AreEqual(records.Count, p.Generated);
                    Assert.Zero(p.Duplicates);
                    Assert.AreEqual(targets * 14, p.Combo);
                    Assert.AreEqual(targets * 140, p.Total);
                    Assert.AreEqual(targets * 9, p.Peak);
                    Assert.AreEqual(targets * 14, p.Retired);
                    Assert.AreEqual(0, p.Lost);
                    Assert.IsFalse(p.Running);
                }
            }
            foreach (int count in new[] { 100, 150, 350, 500, 1000 })
            {
                var records = new List<Record>();
                for (int i = 0; i < count; i++) records.Add(new Record(i, 0, i % 25, int.MaxValue));
                p.Start(records, 25, 0, 3);
                Assert.AreEqual(count, p.Active);
                Assert.AreEqual(count, p.Peak);
                Assert.AreEqual((long)count * int.MaxValue, p.Total);
                p.Advance(2);
                Assert.AreEqual(count, p.Retired);
            }
        }

        /// <summary>测量同一预览实例的生成和动画更新，不把输入准备、像素读回或断言算入帧耗时。</summary>
        [Test]
        public void MeasurePlaybackAndRecycling()
        {
            var p = _window.Playback;
            var canvas = (Canvas)typeof(DamageTextPreviewWindow).GetField("_canvas",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(_window);
            var renderer = canvas.transform.Find("BattleDamageText").GetComponent<CanvasRenderer>();
            var nodes = canvas.GetComponentsInChildren<Transform>(true).Length;
            var timer = new System.Diagnostics.Stopwatch();
            var frames = new double[31];
            Debug.Log($"DamageRun {SystemInfo.processorType} {SystemInfo.graphicsDeviceName} {_window.Preview.width}x{_window.Preview.height}");
            foreach (int count in new[] { 1, 14, 70, 100, 126, 150, 350, 500, 1000 })
            {
                int targets = count % 14 == 0 ? count / 14 : Mathf.Min(25, count);
                var records = new Record[count];
                for (int i = 0; i < count; i++) records[i] = new Record(i, i / targets, i % targets, 1500);
                foreach (double interval in count % 14 == 0 ? new[] { 0.08, 0.0 } : new[] { 0.0 })
                {
                    double first = 0;
                    long firstBytes = 0;
                    for (int pass = 0; pass < 2; pass++)
                    {
                        long before = System.GC.GetAllocatedBytesForCurrentThread();
                        timer.Restart();
                        p.Start(records, targets, interval, 3);
                        timer.Stop();
                        long startBytes = System.GC.GetAllocatedBytesForCurrentThread() - before;
                        if (pass == 0)
                        {
                            first = timer.Elapsed.TotalMilliseconds;
                            firstBytes = startBytes;
                        }
                        // 间隔发射在首批开始回收前进入峰值，连续采样覆盖后续命中与回收。
                        if (interval > 0) p.Advance(0.64);
                        int peak = interval == 0 ? count : targets * 9;
                        Assert.AreEqual(peak, p.Active);
                        Assert.AreEqual(peak * 16, renderer.GetMesh().vertexCount);
                        before = System.GC.GetAllocatedBytesForCurrentThread();
                        for (int i = 0; i < frames.Length; i++)
                        {
                            timer.Restart();
                            p.Advance(1.0 / 60);
                            timer.Stop();
                            frames[i] = timer.Elapsed.TotalMilliseconds;
                        }
                        long bytes = System.GC.GetAllocatedBytesForCurrentThread() - before;
                        System.Array.Sort(frames);
                        p.Advance(3);
                        Assert.AreEqual(count, p.Generated);
                        Assert.AreEqual(peak, p.Peak);
                        Assert.AreEqual(count, p.Combo);
                        Assert.AreEqual(1500L * count, p.Total);
                        Assert.AreEqual(count, p.Retired);
                        Assert.Zero(p.Lost);
                        Assert.Zero(p.Duplicates);
                        Assert.Zero(p.Active);
                        Assert.Zero(renderer.GetMesh().vertexCount);
                        Assert.IsFalse(p.Running || p.ShowingSummary);
                        Assert.AreEqual(nodes, canvas.GetComponentsInChildren<Transform>(true).Length);
                        if (pass == 1)
                            Debug.Log($"DamageRun n={count} gap={interval} peak={peak} start={first:F3}ms/{firstBytes}B median={frames[15]:F3}ms max={frames[30]:F3}ms alloc31={bytes}B nodes={nodes}");
                    }
                }
            }
        }
    }
}
