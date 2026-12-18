using MechStorm.Battle.Units;
using MechStorm.Presentation.UI;
using GameLogic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MechStorm.Presentation.Tests
{
    /// <summary>验证实际预制体的绑定与 AP 分段，避免预览数据进入战斗。</summary>
    public class BattleUnitNameplateTests
    {
        /// <summary>受伤后只改变相应段的长度；恢复和死亡不依赖调试文本。</summary>
        [TestCase(CombatFaction.TeamA)]
        [TestCase(CombatFaction.TeamB)]
        [TestCase(CombatFaction.Neutral)]
        public void ContiguousDurabilityTracksEachGroup(CombatFaction faction)
        {
            var bar = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AssetRaw/UI/UIWdiget/Battle/BattleUnitNameplate.prefab"));
            try
            {
                var owner = new BattleHUDUI();
                var view = owner.CreateWidget<BattleUnitNameplate>(bar);
                Assert.AreSame(owner, view.OwnerWindow);
                Assert.IsTrue(view.IsPrepare);
                view.Bind(2, faction);
                var body = bar.transform.Find("Durability/BodyFill").GetComponent<Image>();
                var parts = bar.transform.Find("Durability/PartsFill").GetComponent<Image>();
                var debug = bar.transform.Find("Durability/DebugValue").GetComponent<TextMeshProUGUI>();
                Assert.IsFalse(debug.gameObject.activeSelf);
                Assert.AreNotEqual(body.color, parts.color);
                Assert.IsEmpty(bar.GetComponentsInChildren<Text>(true));
                Assert.IsNotNull(bar.transform.Find("End/Label").GetComponent<TextMeshProUGUI>());
                void Check(int torso, int limbs, float boundary, float end)
                {
                    view.RefreshValue(torso, 400, limbs, 600);
                    Assert.AreEqual(0f, body.rectTransform.anchorMin.x);
                    Assert.AreEqual(boundary, body.rectTransform.anchorMax.x, .00001f);
                    Assert.AreEqual(boundary, parts.rectTransform.anchorMin.x, .00001f);
                    Assert.AreEqual(end, parts.rectTransform.anchorMax.x, .00001f);
                    Assert.AreEqual(torso > 0, bar.activeSelf);
                }
                Check(400, 600, .4f, 1f);
                Check(400, 500, .4f, .9f);
                Check(300, 500, .3f, .8f);
                debug.gameObject.SetActive(true);
                Check(300, 300, .3f, .6f);
                Assert.AreEqual("600/1000", debug.text);
                Object.DestroyImmediate(debug.gameObject);
                Check(400, 300, .4f, .7f);
                Check(400, 600, .4f, 1f);
                Check(0, 300, 0f, .3f);
            }
            finally
            {
                Object.DestroyImmediate(bar);
            }
        }

        /// <summary>切换 AP 上限不增删节点，行动结束不依赖 AP 用尽。</summary>
        [Test]
        public void PrefabDisplaysDurabilityAndUsesOneSegmentedSlider()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AssetRaw/UI/UIWdiget/Battle/BattleUnitNameplate.prefab");
            var bar = Object.Instantiate(prefab);
            try
            {
                Assert.IsEmpty(bar.GetComponents<MonoBehaviour>());
                Object.DestroyImmediate(bar.transform.Find("Durability/DebugValue").gameObject);
                var view = new BattleHUDUI().CreateWidget<BattleUnitNameplate>(bar);
                view.Bind(3, CombatFaction.TeamB);
                view.RefreshValue(75, 100, 0, 0);
                Assert.AreEqual("03", bar.transform.Find("Badge/UnitId").GetComponent<TextMeshProUGUI>().text);
                Assert.AreEqual(.75f, bar.transform.Find("Durability/BodyFill").GetComponent<RectTransform>().anchorMax.x);
                Assert.AreEqual(1, bar.GetComponentsInChildren<SegmentedSlider>(true).Length);
                var ap = bar.GetComponentInChildren<SegmentedSlider>();
                // 缺少 CanvasRenderer 时值和材质仍能更新，但画面没有任何分段。
                Assert.IsTrue(ap.TryGetComponent<CanvasRenderer>(out _));
                int count = bar.GetComponentsInChildren<Transform>(true).Length;
                foreach (var (current, maximum, ended) in new[] { (2, 4, true), (0, 4, false), (8, 8, false), (0, 0, false) })
                {
                    view.RefreshActionPoint(current, maximum, ended);
                    Assert.AreEqual(current, ap.Value);
                    Assert.AreEqual(maximum, ap.MaxValue);
                    Assert.AreEqual(ended, bar.transform.Find("End").gameObject.activeSelf);
                    Assert.AreEqual(count, bar.GetComponentsInChildren<Transform>(true).Length);
                    Assert.Zero(ap.transform.childCount);
                }
                foreach (var graphic in bar.GetComponentsInChildren<Graphic>(true)) Assert.IsFalse(graphic.raycastTarget);
            }
            finally
            {
                Object.DestroyImmediate(bar);
            }
        }
    }
}
