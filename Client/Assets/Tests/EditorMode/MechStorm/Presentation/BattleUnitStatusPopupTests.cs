using GameLogic;
using MechStorm.Presentation.Config;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace MechStorm.Presentation.Tests
{
    /// <summary>在真实预制体上逐帧推进，检查遮罩、容量及复用。</summary>
    public sealed class BattleUnitStatusPopupTests
    {
        /// <summary>真实窗口实例。</summary>
        private GameObject _root;
        /// <summary>模拟机兵锚点。</summary>
        private RectTransform _bar;
        /// <summary>含一个隐藏模板的实例层。</summary>
        private Transform _layer;
        /// <summary>与实际表现共用的队列。</summary>
        private BattleUnitStatusPopupManager _statusPopupManager;
        /// <summary>独立副本，测试不同占比时不污染正式配置。</summary>
        private BattleUnitStatusPopupStyle _style;

        /// <summary>固定行为基线，避免正式调参改变断言。</summary>
        [SetUp]
        public void SetUp()
        {
            _root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AssetRaw/UI/UIWindow/Battle/BattleUnitOverheadUI.prefab"));
            _bar = (RectTransform)_root.transform.Find("StatusBarLayer");
            _layer = _root.transform.Find("PopupLayer");
            _style = ScriptableObject.CreateInstance<BattleUnitStatusPopupStyle>();
            _statusPopupManager = new BattleUnitStatusPopupManager(new UIBase(), _layer.GetChild(0).gameObject, _style);
        }

        /// <summary>回收临时窗口与样式。</summary>
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_style);
        }

        /// <summary>与战斗相同的采样和投影顺序。</summary>
        private void Advance(float seconds)
        {
            _statusPopupManager.Tick(seconds);
            _statusPopupManager.Project();
        }

        /// <summary>正式配置允许自由调色和改时长，只核对可播放性。</summary>
        [Test]
        public void ConfiguredStyleCanPlayAndFinish()
        {
            var asset = AssetDatabase.LoadAssetAtPath<BattleUnitStatusPopupStyle>("Assets/AssetRaw/Configs/" + nameof(BattleUnitStatusPopupStyle) + ".asset");
            Assert.IsNotEmpty(asset.Bands);
            Assert.Positive(asset.MaxVisible);
            Assert.Positive(asset.Duration);
            var manager = new BattleUnitStatusPopupManager(new UIBase(), _layer.GetChild(0).gameObject, asset);
            manager.EnqueueValue(_bar, "再行动", 1, 0);
            manager.Tick(asset.Duration);
            Assert.IsTrue(manager.IsIdle);
        }

        /// <summary>清空色段或将过渡设得过长时，Inspector 与预览遵守相同时间边界。</summary>
        [Test]
        public void InspectorKeepsOneBandAndClipsWindows()
        {
            var settings = new SerializedObject(_style);
            settings.FindProperty("Bands").arraySize = 0;
            settings.FindProperty("ValueDelay").floatValue = .95f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            Assert.AreEqual(1, _style.Bands.Count);
            Assert.AreEqual(.05f, _style.ValueLength, .001f);
        }

        /// <summary>延迟的色段不能让背景超前，且收束时底图保持完整尺寸。</summary>
        [TestCase(PopupBackgroundMode.Follow, .375f)]
        [TestCase(PopupBackgroundMode.Full, 1f)]
        [TestCase(PopupBackgroundMode.Independent, .5f)]
        public void BackgroundClipsWithoutStretching(PopupBackgroundMode mode, float expected)
        {
            _style.BackgroundMode = mode;
            _style.BackgroundStart = .25f;
            _style.BackgroundLength = .5f;
            _style.Bands[1].Start = .5f;
            _style.Bands[1].Length = .5f;
            _statusPopupManager.Enqueue(_bar, "测试");
            var row = (RectTransform)_layer.GetChild(1);
            var clip = (RectTransform)row.Find("MotionRoot/BackgroundClip");
            var image = (RectTransform)clip.Find("Background");
            Advance(.08f);
            Assert.AreEqual(expected, clip.anchorMax.x, .001f);
            Assert.AreEqual(row.rect.width, image.rect.width);
            Assert.AreEqual(.375f, ((RectTransform)row.Find("MotionRoot/Reveal")).anchorMax.x, .001f);
            Advance(.21f);
            Assert.AreEqual(1, clip.anchorMax.x);
            Assert.AreEqual(row.rect.width, image.rect.width);
        }

        /// <summary>指定节点的延迟覆盖左右两区，零停顿不会吞掉渐入。</summary>
        [TestCase(PopupTextOrigin.Start, 0f)]
        [TestCase(PopupTextOrigin.Progress, .08f)]
        [TestCase(PopupTextOrigin.Reveal, .16f)]
        public void TextDelayAppliesAcrossTheSweep(PopupTextOrigin origin, float start)
        {
            _style.FullHold = 0;
            _style.TextOrigin = origin;
            _style.TextProgress = .5f;
            _style.TextDelay = .04f;
            _style.TextLength = .04f;
            _statusPopupManager.Enqueue(_bar, "测试");
            var row = _layer.GetChild(1);
            var text = row.Find("MotionRoot/ContentMask").GetComponent<CanvasGroup>();
            var covered = row.Find("MotionRoot/CoveredContent").GetComponent<CanvasGroup>();
            Advance(start + .03f);
            Assert.Zero(covered.alpha);
            Assert.Zero(text.alpha);
            Advance(.03f);
            Assert.AreEqual(.1f, covered.alpha, .001f);
            Advance(.03f);
            Assert.AreEqual(.2f, covered.alpha, .001f);
        }

        /// <summary>铺满前已绑定图文，覆盖区和收束区的动画互不替代。</summary>
        [TestCase(0f)]
        [TestCase(.2f)]
        [TestCase(1f)]
        public void CoveredTextSamplesAnimationBeforeAndDuringSweep(float opacity)
        {
            _style.CoveredOpacity = opacity;
            _bar.localScale = Vector3.one * .85f;
            _statusPopupManager.EnqueueValue(_bar, "再行动", 1, 0);
            var row = (RectTransform)_layer.GetChild(1);
            var covered = (RectTransform)row.Find("MotionRoot/CoveredContent");
            var label = covered.Find("StatusName").GetComponent<TextMeshProUGUI>();
            var alpha = covered.GetComponent<CanvasGroup>();
            Assert.AreEqual("再行动", label.text);
            Assert.AreEqual("1", covered.Find("ValueGroup/Before").GetComponent<TextMeshProUGUI>().text);
            float width = label.rectTransform.rect.width;
            Advance(.08f);
            Assert.Zero(alpha.alpha);
            Advance(.08f);
            Assert.AreEqual(1, covered.anchorMax.x, .001f);
            Assert.Zero(alpha.alpha);
            Advance(.025f);
            Assert.AreEqual(opacity * .5f, alpha.alpha, .001f);
            Assert.Zero(((RectTransform)row.Find("MotionRoot/Reveal")).anchorMin.x);
            Assert.Zero(covered.GetComponent<RectMask2D>().padding.x);
            Advance(.025f);
            Assert.AreEqual(opacity, alpha.alpha, .001f);
            Assert.AreEqual(0f, covered.GetComponent<RectMask2D>().padding.x, .000001f);
            Assert.Less(covered.GetSiblingIndex(), row.Find("MotionRoot/Reveal").GetSiblingIndex());
            Advance(.08f);
            Assert.AreEqual(opacity, alpha.alpha, .001f);
            Assert.AreEqual(row.rect.width * .85f * .5f, covered.GetComponent<RectMask2D>().padding.x, .001f);
            Assert.AreEqual(Mathf.Lerp(opacity, 1, .7f), row.Find("MotionRoot/ContentMask").GetComponent<CanvasGroup>().alpha, .001f);
            Assert.AreEqual(width, label.rectTransform.rect.width);
            Advance(.1f);
            Assert.AreEqual(1, row.Find("MotionRoot/ContentMask").GetComponent<CanvasGroup>().alpha);
            Assert.Zero(covered.anchorMax.x);
        }

        /// <summary>覆盖区设为零时保留原来的纯扫光效果。</summary>
        [Test]
        public void BackgroundIsFullFromStartAndContentWaitsForLeftEdge()
        {
            foreach (var band in _style.Bands) band.Tint.a = .1f;
            _style.BackgroundMode = PopupBackgroundMode.Full;
            _style.FullHold = 0;
            _style.CoveredOpacity = 0;
            _style.Sweep = AnimationCurve.Linear(.5f, 0, 1, 1);
            _statusPopupManager.EnqueueValue(_bar, "再行动", 1, 0);
            var row = (RectTransform)_layer.GetChild(1);
            var background = row.Find("MotionRoot/BackgroundClip/Background").GetComponent<Image>();
            var content = row.Find("MotionRoot/ContentMask").GetComponent<CanvasGroup>();
            var sweep = row.Find("MotionRoot/Reveal/ColorBandTemplate").GetComponent<Image>();
            foreach (float step in new[] { 0, .08f, .08f, .04f })
            {
                Advance(step);
                Assert.AreEqual(row.rect.width, background.rectTransform.rect.width);
                Assert.AreEqual(_style.Background, background.color);
                Assert.AreEqual(.1f, sweep.color.a);
                Assert.Zero(row.Find("MotionRoot/CoveredContent").GetComponent<CanvasGroup>().alpha);
                Assert.Zero(((RectTransform)content.transform).anchorMax.x);
            }
            Advance(.08f);
            Assert.Greater(content.alpha, 0);
            Assert.AreEqual(.5f, ((RectTransform)content.transform).anchorMax.x, .001f);
            Assert.AreEqual(_style.Background, background.color);
        }

        /// <summary>九宫格和自定义底板曲线不能残留在复用的纯色条上。</summary>
        [Test]
        public void BackgroundSpriteAndCurveResetForPlainPopup()
        {
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 2, 2), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one);
            try
            {
                _style.BackgroundSprite = sprite;
                _style.BackOpacity = AnimationCurve.Linear(0, .25f, 1, 1);
                _statusPopupManager.Enqueue(_bar, "防御提升");
                var background = _layer.GetChild(1).Find("MotionRoot/BackgroundClip/Background").GetComponent<Image>();
                Assert.AreSame(sprite, background.sprite);
                Assert.AreEqual(Image.Type.Sliced, background.type);
                Assert.AreEqual(_style.Background.a * .25f, background.color.a, .001f);
                Advance(.4f);
                Assert.AreEqual(_style.Background, background.color);
                _statusPopupManager.Clear();
                Assert.IsNull(background.sprite);
                _style.BackgroundSprite = null;
                _statusPopupManager.EnqueueResource(_bar, "恢复", PopupResource.AP, 1);
                Assert.IsNull(background.sprite);
                Assert.AreEqual(Image.Type.Simple, background.type);
            }
            finally
            {
                Object.DestroyImmediate(sprite);
            }
        }

        /// <summary>扫光不拉伸图文。</summary>
        [Test]
        public void GoldSweepRevealsFixedSizeTextAndFades()
        {
            _statusPopupManager.Enqueue(_bar, "攻击提升");
            Advance(.08f);
            var view = _layer.GetChild(1);
            var gold = (RectTransform)view.Find("MotionRoot/Reveal");
            var clip = (RectTransform)view.Find("MotionRoot/ContentMask");
            var label = clip.Find("StatusName").GetComponent<TextMeshProUGUI>();
            float width = label.rectTransform.rect.width;
            Assert.AreEqual(.5f, gold.anchorMax.x, .001f);
            Assert.Zero(clip.anchorMax.x);
            Assert.IsTrue(clip.GetComponent<RectMask2D>().enabled);
            Advance(.21f);
            Assert.AreEqual(.5f, gold.anchorMin.x, .001f);
            Assert.AreEqual(gold.anchorMin.x, clip.anchorMax.x);
            Advance(.1f);
            Assert.IsFalse(gold.gameObject.activeSelf);
            Assert.AreEqual(1, clip.anchorMax.x);
            Assert.AreEqual(width, label.rectTransform.rect.width);
            Assert.AreEqual("攻击提升", label.text);
            Advance(.905f);
            Assert.AreEqual(.5f, view.GetComponent<CanvasGroup>().alpha, .001f);
            foreach (var graphic in view.GetComponentsInChildren<Graphic>(true)) Assert.IsFalse(graphic.raycastTarget);
            Advance(.2f);
            Assert.IsFalse(view.gameObject.activeSelf);
        }

        /// <summary>验证双色极值及收束分界。</summary>
        [TestCase(0f)]
        [TestCase(.7f)]
        [TestCase(.75f)]
        [TestCase(.8f)]
        [TestCase(1f)]
        public void TwoBandsRespectWeightsAndAdvance(float ratio)
        {
            _style.Bands[0].Weight = ratio;
            _style.Bands[1].Weight = 1 - ratio;
            _style.GoldAdvance = AnimationCurve.Linear(0, 0, 1, 1);
            _statusPopupManager.Enqueue(_bar, "再行动");
            var reveal = (RectTransform)_layer.GetChild(1).Find("MotionRoot/Reveal");
            var gold = (RectTransform)reveal.GetChild(0);
            var light = (RectTransform)reveal.GetChild(1);
            Advance(.08f);
            Assert.AreEqual(.5f, reveal.anchorMax.x, .001f);
            Assert.AreEqual(ratio, gold.anchorMax.x, .001f);
            Advance(.08f);
            Assert.AreEqual(ratio, light.anchorMin.x, .001f);
            Assert.AreEqual(1, reveal.anchorMax.x, .001f);
            Advance(.13f);
            Assert.AreEqual((1 + ratio) * .5f, gold.anchorMax.x, .001f);
            Assert.AreEqual(gold.anchorMax.x, light.anchorMin.x);
            Assert.AreEqual(.76f, reveal.parent.Find("ContentMask").GetComponent<CanvasGroup>().alpha, .001f);
        }

        /// <summary>延迟段紧贴前段且不污染单色复用。</summary>
        [Test]
        public void DelayedThirdBandStartsAtSecondBoundaryAndRecycles()
        {
            _style.Bands.Add(new PopupBand { Start = .5f, Length = .5f, Weight = 100, Tint = Color.cyan });
            _statusPopupManager.Enqueue(_bar, "测试");
            Advance(.08f);
            var reveal = (RectTransform)_layer.GetChild(1).Find("MotionRoot/Reveal");
            Assert.AreEqual(.25f, reveal.anchorMax.x, .001f);
            var third = (RectTransform)reveal.GetChild(2);
            Assert.Zero(third.rect.width);
            Advance(.04f);
            Assert.AreEqual(((RectTransform)reveal.GetChild(1)).anchorMax.x, third.anchorMin.x);
            Assert.AreEqual(Color.cyan, third.GetComponent<Image>().color);
            Advance(.04f);
            Assert.AreEqual(.5f, third.anchorMin.x, .001f);
            _statusPopupManager.Clear();
            _style.Bands.RemoveRange(1, 2);
            _statusPopupManager.Enqueue(_bar, "单色");
            Advance(.16f);
            Assert.AreEqual(1, ((RectTransform)reveal.GetChild(0)).anchorMax.x);
            Assert.IsFalse(third.GetComponent<Image>().enabled);
        }

        /// <summary>资源各自入场与回收。</summary>
        [Test]
        public void ResourceChangesAreSeparateSingleRows()
        {
            _statusPopupManager.EnqueueResource(_bar, "恢复", PopupResource.PP, -1);
            _statusPopupManager.EnqueueResource(_bar, "恢复", PopupResource.AP, 3);
            Advance(.08f);
            var pp = _layer.GetChild(1);
            Assert.IsTrue(pp.Find("MotionRoot/Reveal").gameObject.activeSelf);
            Assert.AreEqual(2, _layer.childCount);
            Advance(.38f);
            var ap = _layer.GetChild(2);
            Assert.IsFalse(ap.Find("MotionRoot/Reveal").gameObject.activeSelf);
            Assert.AreEqual(.5f, ap.GetComponent<CanvasGroup>().alpha, .001f);
            foreach (var row in new[] { pp, ap })
                Assert.AreEqual(40, ((RectTransform)row.Find("MotionRoot/BackgroundClip/Background")).rect.height);
            StringAssert.Contains("PP</color> <color=#FF626B>-1 ↓", pp.Find("MotionRoot/ContentMask/StatusName").GetComponent<TextMeshProUGUI>().text);
            StringAssert.Contains("AP</color> <color=#63DB93>+3 ↑", ap.Find("MotionRoot/ContentMask/StatusName").GetComponent<TextMeshProUGUI>().text);
            Advance(.97f);
            Assert.IsFalse(pp.gameObject.activeSelf);
            Assert.IsTrue(ap.gameObject.activeSelf);
        }

        /// <summary>独立字号不能改变标题，也不能在复用为固定值后残留。</summary>
        [Test]
        public void ValueFontAndIncreasingValuesStayIndependentOfTitle()
        {
            _style.FontSize = 20;
            _style.ValueFontSize = 28;
            _statusPopupManager.EnqueueValue(_bar, "天赋叠层", 9, 10);
            Advance(.65f);
            var row = _layer.GetChild(1).Find("MotionRoot");
            foreach (string layer in new[] { "ContentMask", "CoveredContent" })
            {
                var content = row.Find(layer);
                Assert.AreEqual(20, content.Find("StatusName").GetComponent<TextMeshProUGUI>().fontSizeMax);
                var before = content.Find("ValueGroup/Before").GetComponent<TextMeshProUGUI>();
                var after = content.Find("ValueGroup/After").GetComponent<TextMeshProUGUI>();
                Assert.AreEqual("9", before.text);
                Assert.AreEqual("10", after.text);
                Assert.AreEqual(28, before.fontSizeMax);
                Assert.AreEqual(28, after.fontSizeMax);
            }
            var next = row.Find("ContentMask/ValueGroup/After").GetComponent<TextMeshProUGUI>();
            Assert.AreEqual(.5f, next.alpha, .001f);
            Advance(.15f);
            Assert.AreEqual(1, next.alpha);
            _statusPopupManager.Clear();
            _style.ValueFontSize = 0;
            _statusPopupManager.EnqueueValue(_bar, "护盾", 3);
            var fixedValue = row.Find("ContentMask/ValueGroup/Before").GetComponent<TextMeshProUGUI>();
            Assert.AreEqual("3", fixedValue.text);
            Assert.AreEqual(20, fixedValue.fontSizeMax);
            Assert.IsFalse(next.enabled);
        }

        /// <summary>数位减少时宽度不变。</summary>
        [Test]
        public void CounterChangesOnlyDuringHoldWithoutMovingTitle()
        {
            _statusPopupManager.EnqueueValue(_bar, "再行动", 10, 9);
            Advance(.55f);
            var row = (RectTransform)_layer.GetChild(1);
            var values = row.Find("MotionRoot/ContentMask/ValueGroup");
            var old = values.Find("Before").GetComponent<TextMeshProUGUI>();
            var next = values.Find("After").GetComponent<TextMeshProUGUI>();
            float width = row.rect.width;
            Assert.AreEqual("10", old.text);
            Assert.AreEqual("9", next.text);
            Assert.AreEqual(1, old.alpha);
            Assert.Zero(next.alpha);
            Advance(.10f);
            Assert.AreEqual(.5f, next.alpha, .001f);
            Assert.Greater(old.rectTransform.anchoredPosition.y, next.rectTransform.anchoredPosition.y);
            Advance(.10f);
            Assert.Zero(old.alpha);
            Assert.AreEqual(1, next.alpha);
            Assert.AreEqual(width, row.rect.width);
            _statusPopupManager.Clear();
            _statusPopupManager.EnqueueValue(_bar, "固定", 0);
            Advance(.9f);
            Assert.AreEqual("0", old.text);
            Assert.AreEqual(1, old.alpha);
            Assert.IsFalse(next.enabled);
            _statusPopupManager.Clear();
            _statusPopupManager.Enqueue(_bar, "普通");
            Advance(.4f);
            Assert.IsFalse(values.gameObject.activeSelf);
        }

        /// <summary>跳转同时遵守容量和间隔。</summary>
        [Test]
        public void SequenceSeekRespectsCapacityAndScaledDuration()
        {
            Assert.AreEqual(1.42f, _style.Duration, .001f);
            Assert.AreEqual(3.14f, BattleUnitStatusPopupManager.CalculateBatchDuration(_style, 5), .001f);
            _style.ScaleDuration(2.84f);
            Assert.AreEqual(.1f, _style.FullHold, .001f);
            Assert.AreEqual(.1f, _style.TextLength, .001f);
            Assert.AreEqual(.32f, _style.Expand, .001f);
            Assert.AreEqual(.4f, _style.ValueDelay * _style.Hold, .001f);
            Assert.AreEqual(.30f, _style.Interval);
            _style.MaxVisible = 2;
            foreach (string text in new[] { "甲", "乙", "丙", "丁", "戊" }) _statusPopupManager.Enqueue(_bar, text);
            Advance(3.25f);
            Assert.AreEqual(3, _layer.childCount);
            Assert.AreEqual("丁", _layer.GetChild(2).Find("MotionRoot/ContentMask/StatusName").GetComponent<TextMeshProUGUI>().text);
            Assert.IsFalse(_layer.GetChild(2).Find("MotionRoot/Reveal").gameObject.activeSelf);
            Assert.AreEqual(8.52f, BattleUnitStatusPopupManager.CalculateBatchDuration(_style, 5), .001f);
            Advance(5.28f);
            Assert.IsTrue(_statusPopupManager.IsIdle);
        }

        /// <summary>跨串复用恢复首条扫光。</summary>
        [Test]
        public void NewChainReusesCounterViewAsResourceWithFreshSweep()
        {
            _statusPopupManager.EnqueueValue(_bar, "再行动", 1, 0);
            Advance(.7f);
            var view = _layer.GetChild(1);
            Assert.AreEqual("0", view.Find("MotionRoot/ContentMask/ValueGroup/After").GetComponent<TextMeshProUGUI>().text);
            Advance(.75f);
            Assert.IsTrue(_statusPopupManager.IsIdle);
            _statusPopupManager.EnqueueResource(_bar, "恢复", PopupResource.AP, 1);
            Advance(.08f);
            Assert.AreSame(view, _layer.GetChild(1));
            Assert.IsTrue(view.Find("MotionRoot/Reveal").gameObject.activeSelf);
            Assert.IsFalse(view.Find("MotionRoot/ContentMask/ValueGroup").gameObject.activeSelf);
        }

        /// <summary>不同机兵独立判定首条。</summary>
        [Test]
        public void ParallelUnitsOpenSeparatelyAndQueueRestartsAfterIdle()
        {
            _statusPopupManager.Enqueue(_bar, "攻击");
            _statusPopupManager.Enqueue(_bar, "防御");
            Advance(.3f);
            _statusPopupManager.Enqueue((RectTransform)_root.transform, "护盾");
            Advance(.08f);
            Assert.IsFalse(_layer.GetChild(2).Find("MotionRoot/Reveal").gameObject.activeSelf);
            Assert.IsTrue(_layer.GetChild(3).Find("MotionRoot/Reveal").gameObject.activeSelf);
            Advance(1.4f);
            Assert.IsTrue(_statusPopupManager.IsIdle);
            _statusPopupManager.Enqueue(_bar, "恢复");
            Advance(.08f);
            Assert.IsTrue(_layer.GetChild(3).Find("MotionRoot/Reveal").gameObject.activeSelf);
        }

        /// <summary>空缺行不占位，资源条和图文来回复用时不残留旧样式。</summary>
        [Test]
        public void SingleResourceResetsWhenReusedAsBadge()
        {
            _statusPopupManager.EnqueueResource(_bar, "测试", PopupResource.PP, 0);
            _statusPopupManager.EnqueueResource(_bar, "测试", PopupResource.AP, 0);
            Assert.IsTrue(_statusPopupManager.IsIdle);
            _statusPopupManager.EnqueueResource(_bar, "测试", PopupResource.PP, 0);
            _statusPopupManager.EnqueueResource(_bar, "测试", PopupResource.AP, -2);
            Advance(.3f);
            var view = _layer.GetChild(1);
            var content = view.Find("MotionRoot/ContentMask");
            var initial = content.Find("Initial").GetComponent<TextMeshProUGUI>();
            var label = content.Find("StatusName").GetComponent<TextMeshProUGUI>();
            StringAssert.Contains("AP</color> <color=#FF626B>-2 ↓", label.text);
            Assert.IsFalse(initial.enabled);
            Assert.IsFalse(content.Find("Badge").gameObject.activeSelf);
            _statusPopupManager.Clear();
            _statusPopupManager.Enqueue(_bar, "再行动");
            Advance(.08f);
            Assert.IsTrue(view.Find("MotionRoot/Reveal").gameObject.activeSelf);
            Assert.IsTrue(content.Find("Badge").gameObject.activeSelf);
            Assert.IsTrue(initial.enabled);
            Assert.AreEqual("再", initial.text);
            Assert.AreEqual(44, initial.rectTransform.rect.width);
            _statusPopupManager.Clear();
            _statusPopupManager.EnqueueResource(_bar, "测试", PopupResource.PP, 2);
            _statusPopupManager.EnqueueResource(_bar, "测试", PopupResource.AP, 0);
            Advance(.31f);
            StringAssert.Contains("PP</color> <color=#63DB93>+2 ↑", label.text);
            Assert.IsFalse(initial.enabled);
            Assert.AreEqual(2, _layer.childCount);
        }

        /// <summary>容量限制只影响本机兵。</summary>
        [Test]
        public void FourthWaitsForFreeSlotAndOtherUnitPlaysImmediately()
        {
            foreach (var title in new[] { "攻击", "防御", "移动", "恢复" }) _statusPopupManager.Enqueue(_bar, title);
            Advance(.29f);
            Assert.AreEqual(2, _layer.childCount);
            Advance(.02f);
            Advance(.31f);
            Advance(.31f);
            Assert.AreEqual(4, _layer.childCount);
            var first = _layer.GetChild(1);
            _statusPopupManager.Enqueue((RectTransform)_root.transform, "护盾");
            Advance(.01f);
            Assert.AreEqual(5, _layer.childCount);
            Advance(.49f);
            Assert.AreEqual(5, _layer.childCount);
            Assert.AreEqual("恢复", first.Find("MotionRoot/ContentMask/StatusName").GetComponent<TextMeshProUGUI>().text);
            _statusPopupManager.Clear();
            Assert.IsTrue(_statusPopupManager.IsIdle);
            foreach (Transform item in _layer) Assert.IsFalse(item.gameObject.activeSelf);
        }
    }
}
