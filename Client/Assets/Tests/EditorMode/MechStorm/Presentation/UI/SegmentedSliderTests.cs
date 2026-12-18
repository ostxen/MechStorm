using NUnit.Framework;
using UnityEngine;
using MechStorm.Presentation.UI;

namespace MechStorm.Presentation.Tests.UI
{
    public sealed class SegmentedSliderTests
    {
        private GameObject _gameObject;
        private SegmentedSlider _slider;

        [SetUp]
        public void SetUp()
        {
            _gameObject = new GameObject("SegmentedSliderTest");
            _slider = _gameObject.AddComponent<SegmentedSlider>();
            _slider.MinValue = 0f;
            _slider.MaxValue = 5f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_gameObject);
        }

        /// <summary>分段只依赖上限；数值不变时不重新提交材质。</summary>
        [Test]
        public void ValueChangesOnlyDirtyTheRequiredState()
        {
            Assert.IsTrue(_slider.TryGetComponent<CanvasRenderer>(out _));
            _slider.SetValue(5, 8);
            int vertices = 0, materials = 0;
            _slider.RegisterDirtyVerticesCallback(() => vertices++);
            _slider.RegisterDirtyMaterialCallback(() => materials++);
            _slider.SetValue(5, 8);
            Assert.Zero(vertices);
            Assert.Zero(materials);
            _slider.SetValue(4, 8);
            Assert.Zero(vertices);
            Assert.AreEqual(1, materials);
            Assert.AreEqual(4f, _slider.material.GetFloat("_Value"));
            _slider.SetValue(4, 10);
            Assert.AreEqual(1, vertices);
            Assert.AreEqual(10f, _slider.material.GetFloat("_MaxValue"));
            _slider.SetRange(2f, 10f);
            Assert.AreEqual(2f, _slider.material.GetFloat("_MinValue"));
            Assert.AreEqual(1, vertices);
        }

        /// <summary>启用控件时保留外部监听，方向同步到实际材质。</summary>
        [Test]
        public void DirectionAndListenersSurviveReenable()
        {
            bool notified = false;
            _slider.onCullStateChanged.AddListener(_ => notified = true);
            _slider.SetFillDirection(SegmentedSliderFillDirection.RightToLeft);
            Assert.AreEqual(1f, _slider.material.GetFloat("_FillDirection"));
            _gameObject.SetActive(false);
            _gameObject.SetActive(true);
            _slider.onCullStateChanged.Invoke(true);
            Assert.IsTrue(notified);
            Assert.AreEqual(1f, _slider.material.GetFloat("_FillDirection"));
        }

        [Test]
        public void WholeNumbers_RoundsValue()
        {
            _slider.WholeNumbers = true;
            _slider.Value = 2.6f;

            Assert.AreEqual(3f, _slider.Value);
        }

        [Test]
        public void SetValue_UpdatesNumericRangeAndSegmentCount()
        {
            _slider.WholeNumbers = true;
            _slider.SetValue(3, 7);

            Assert.AreEqual(0f, _slider.MinValue);
            Assert.AreEqual(7f, _slider.MaxValue);
            Assert.AreEqual(3f, _slider.Value);
        }

        [Test]
        public void SetValue_ClampsToRange()
        {
            _slider.WholeNumbers = true;
            _slider.SetValue(99f);

            Assert.AreEqual(5f, _slider.Value);
        }

        [Test]
        public void SetRange_ClampsCurrentValueToNewRange()
        {
            _slider.Value = 5f;

            _slider.SetRange(1f, 3f);

            Assert.AreEqual(1f, _slider.MinValue);
            Assert.AreEqual(3f, _slider.MaxValue);
            Assert.AreEqual(3f, _slider.Value);
        }

        [Test]
        public void SetHighlight_StoresCountDirectionAndAnchor()
        {
            _slider.SetHighlight(2,
                SegmentedSliderHighlightDirection.RightToLeft,
                SegmentedSliderHighlightAnchor.FilledEdge);

            Assert.AreEqual(2, _slider.highlightCount);
            Assert.AreEqual(
                SegmentedSliderHighlightDirection.RightToLeft,
                _slider.highlightDirection);
            Assert.AreEqual(
                SegmentedSliderHighlightAnchor.FilledEdge,
                _slider.highlightAnchor);
        }

        [Test]
        public void HighlightCount_IsClampedToMaxValue()
        {
            _slider.highlightCount = 99;

            Assert.AreEqual(5, _slider.highlightCount);
        }

        [Test]
        public void SetHighlight_UsesFilledEdgeAndRequestedCount()
        {
            _slider.SetHighlight(2);

            Assert.AreEqual(2, _slider.highlightCount);
            Assert.AreEqual(
                SegmentedSliderHighlightDirection.RightToLeft,
                _slider.highlightDirection);
            Assert.AreEqual(
                SegmentedSliderHighlightAnchor.FilledEdge,
                _slider.highlightAnchor);
        }

        [Test]
        public void HighlightMode_None_PreservesHighlightConfiguration()
        {
            _slider.SetHighlight(2);

            _slider.highlightMode = SegmentedSliderHighlightMode.None;

            Assert.AreEqual(2, _slider.highlightCount);

            _slider.highlightMode = SegmentedSliderHighlightMode.Contiguous;

            Assert.AreEqual(2, _slider.highlightCount);
        }

        [Test]
        public void ClearHighlight_DisablesHighlight()
        {
            _slider.SetHighlight(2);

            _slider.ClearHighlight();

            Assert.AreEqual(0, _slider.highlightCount);
        }

        [Test]
        public void SetHighlight_WithValueAndMaxValue_SetsValueAndCount()
        {
            _slider.SetValue(6, 10);
            _slider.SetHighlight(2);

            Assert.AreEqual(6f, _slider.Value);
            Assert.AreEqual(10f, _slider.MaxValue);
            Assert.AreEqual(2, _slider.highlightCount);
        }
    }
}
