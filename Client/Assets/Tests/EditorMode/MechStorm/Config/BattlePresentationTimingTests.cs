using MechStorm.Presentation.FloatingCombatText;
using MechStorm.Presentation.DamageSummary;
using MechStorm.Presentation.Config;
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using GameLogic;
using MechStorm.Battle.Actions;
using MechStorm.Battle.Statistics;
using MechStorm.Presentation.Cameras;
using MechStorm.Presentation.Units;
using MechStorm.Runtime;
using NUnit.Framework;
using TEngine.Extensions.PlayableAnimation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using GridPoint = MechStorm.Battle.Foundation.Vector2Int;

namespace MechStorm.Config.Tests
{
    /// <summary>用关卡一的正式流程检查规则先完成、画面后交接的时序。</summary>
    public sealed class BattlePresentationTimingTests
    {
        /// <summary>只在测试侧读取宿主状态及调用现有交互入口。</summary>
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        /// <summary>读取当前界面持有的对象。</summary>
        private static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Instance).GetValue(owner);

        /// <summary>在窗口异步加载完成后使用其按钮。</summary>
        private static object Window<T>() => GameModule.UI.GetType().GetMethod("GetWindow", Instance).Invoke(GameModule.UI, new object[] { typeof(T).FullName });

        /// <summary>通过真实按钮绑定进入下一阶段。</summary>
        private static IEnumerator Click<T>(string name, string boundEvent = null)
        {
            // 窗口进入栈、按钮可见时，异步打开窗口的流程可能还没有订阅事件。
            yield return Until(() => Window<T>() is object window && (boundEvent == null || Field<Action>(window, boundEvent) != null) &&
                Field<Component>(window, name) is Component button && button.gameObject.activeInHierarchy &&
                (bool)button.GetType().GetProperty("interactable").GetValue(button), name);
            var control = Field<Component>(Window<T>(), name);
            ((UnityEngine.Events.UnityEvent)control.GetType().GetProperty("onClick").GetValue(control)).Invoke();
        }

        /// <summary>等待真实完成条件，超时仅用于指出卡住的步骤。</summary>
        private static IEnumerator Until(Func<bool> ready, string step)
        {
            float deadline = Time.realtimeSinceStartup + 30;
            while (!ready())
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, step);
                yield return null;
            }
        }

        /// <summary>移动和攻击期间不交接输入、镜头和胜负，重战后不继承旧局。</summary>
        [UnityTest]
        public IEnumerator LastHitWaitsForBothUnitsAndRestartIsClean()
        {
            yield return new EnterPlayMode();
            yield return RunBattle();
            yield return new ExitPlayMode();
        }

        /// <summary>隔离域重载时会重放的测试入口，不在重放时访问已销毁的战斗对象。</summary>
        private static IEnumerator RunBattle()
        {
            Assert.IsTrue(Application.isPlaying);
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/main.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return Until(() => GameObject.Find("m_btn_Start") != null, "开始界面");
            yield return Click<StartUI>("m_btn_Start");
            yield return Click<MainUI>("m_btnPlay");
            yield return Until(() => Window<BattlePreparationUI>() != null && Field<Action>(Window<BattlePreparationUI>(), "MenuRequested") != null, "准备界面");
            var battle = (ProcedureBattle)Field<Action>(Window<BattlePreparationUI>(), "MenuRequested").Target;
            var previous = Field<BattleRuntime>(battle, "_runtime");
            var oldRoot = previous.UnitRoot;
            var layer = (BattleUnitOverheadUI)Window<BattleUnitOverheadUI>();
            Assert.IsNull(Window<BattleHUDUI>(), "准备阶段不能提前加载操作面板");
            var start = Field<Component>(Window<BattlePreparationUI>(), "m_btnEnterBattle");
            yield return Until(() =>
            {
                if (Window<LoadingUI>() == null) return true;
                Assert.IsFalse(start.gameObject.activeSelf, "加载期间不应显示开始按钮");
                return false;
            }, "准备加载结束");
            Assert.IsTrue(start.gameObject.activeInHierarchy);
            Assert.IsTrue((bool)start.GetType().GetProperty("interactable").GetValue(start));
            Assert.IsTrue(layer.Visible);
            Assert.IsNull(layer.GraphicRaycaster);
            Assert.AreEqual(previous.Level.Units.Count, previous.CombatUnitVisuals.Count);
            var children = (IList)typeof(UIBase).GetField("ListChild", Instance).GetValue(layer);
            Assert.AreEqual(previous.Level.Units.Count, children.Count);
            foreach (BattleUnitNameplate item in children)
            {
                Assert.AreSame(layer, item.OwnerWindow);
                Assert.AreSame(layer, item.Parent);
                Assert.AreSame(layer.transform.Find("StatusBarLayer"), item.transform.parent);
                Assert.IsTrue(item.IsPrepare);
            }
            foreach (var unit in previous.Level.Units)
            {
                var bar = layer.transform.Find($"StatusBarLayer/Nameplate_{unit.UnitId}");
                var fill = (RectTransform)bar.Find("Durability/BodyFill");
                Assert.AreEqual((float)unit.MechRuntime.CurrentDurability / unit.Mech.MaxDurability, fill.anchorMax.x, .00001f);
                var ap = bar.GetComponentInChildren<MechStorm.Presentation.UI.SegmentedSlider>(true);
                Assert.AreEqual(unit.PilotRuntime.CurrentActionPoint, ap.Value);
                Assert.AreEqual(unit.Pilot.MaxActionPoint, ap.MaxValue);
            }
            var overhead = Field<BattleUnitOverheadPresenter>(battle, "_overheadPresenter");
            Assert.IsTrue(Field<Delegate>(previous, "UnitHit").GetInvocationList().Any(d => d.Target == overhead));
            Assert.IsTrue(Field<Delegate>(previous, "UnitStatusChanged").GetInvocationList().Any(d => d.Target == overhead));
            // 在真实窗口中检查回显的开关和游标，不补播启用前的历史。
            var toggle = Field<Action>(layer, "DebugToggleRequested");
            var update = Field<Action<float>>(layer, "DebugUpdated");
            toggle();
            update(0);
            Assert.AreEqual(1, layer.transform.Cast<Transform>().Count(row => row.name == "DebugFeedRow" && row.gameObject.activeSelf));
            toggle();
            Assert.IsFalse(layer.transform.Cast<Transform>().Any(row => row.name == "DebugFeedRow" && row.gameObject.activeSelf));
            var popupLayer = layer.transform.Find("PopupLayer");
            var unitForPopup = previous.Session.CurrentCombatUnit;
            foreach (var title in new[] { "攻击提升", "防御提升", "移动提升", "护盾" }) layer.ShowStatusPopup(unitForPopup.UnitId, title);
            yield return Until(() => popupLayer.childCount == 4, "同机兵连续三条入场");
            var popup = (RectTransform)popupLayer.GetChild(1);
            var anchorBar = (RectTransform)layer.transform.Find($"StatusBarLayer/Nameplate_{unitForPopup.UnitId}");
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(anchorBar.anchoredPosition, popup.anchoredPosition);
            Assert.AreEqual(anchorBar.localScale, popup.localScale);
            yield return Click<BattlePreparationUI>("m_btnEcs");
            yield return Click<BattleMenuUI>("m_btnRestart", "RestartRequested");
            Assert.IsNull(previous.Session, "重战应释放旧会话");
            Assert.IsFalse(Field<Delegate>(previous, "UnitHit")?.GetInvocationList().Any(d => d.Target == overhead) == true);
            Assert.IsFalse(Field<Delegate>(previous, "UnitStatusChanged")?.GetInvocationList().Any(d => d.Target == overhead) == true);
            Assert.IsNull(Field<Delegate>(layer, "DebugToggleRequested"));
            Assert.IsNull(Field<Delegate>(layer, "DebugUpdated"));
            yield return Until(() => battle.CurrentPhase == BattleFlowPhase.Preparation && oldRoot == null, "重战");
            var fresh = Field<BattleRuntime>(battle, "_runtime");
            Assert.AreNotSame(previous, fresh);
            Assert.IsTrue(!popupLayer && !popup, "重战回收飘条和队列");
            Assert.IsTrue(layer.gameObject == null, "重战后应释放头顶条画布");
            Assert.AreNotSame(layer, Window<BattleUnitOverheadUI>());
            Assert.IsNull(Window<BattleHUDUI>());
            Assert.IsFalse(fresh.IsPresentingAction || fresh.Session.IsBattleEnded);
            var newRoot = fresh.UnitRoot;
            yield return Click<BattlePreparationUI>("m_btnEcs");
            yield return Click<BattleMenuUI>("m_btnRetreat", "ExitRequested");
            yield return Until(() => Window<MainUI>() != null && newRoot == null, "撤退");
            Assert.IsNull(Window<BattleHUDUI>());
            Assert.IsNull(Window<BattleUnitOverheadUI>());
            Assert.IsTrue(UIModule.UIRoot.Find(nameof(BattleUnitOverheadUI)) == null);
            yield return Click<MainUI>("m_btnPlay");
            yield return Until(() => Window<BattlePreparationUI>() != null && Field<Action>(Window<BattlePreparationUI>(), "MenuRequested") != null, "重新出战");
            battle = (ProcedureBattle)Field<Action>(Window<BattlePreparationUI>(), "MenuRequested").Target;
            yield return CheckFeedbackEdges(battle);
            foreach (var interruption in new[] { Interrupt.BeforeHit, Interrupt.AfterHit, Interrupt.Retreat })
            {
                yield return Until(() => Window<BattlePreparationUI>() != null && Field<Action>(Window<BattlePreparationUI>(), "MenuRequested") != null, "中断后重新准备");
                battle = (ProcedureBattle)Field<Action>(Window<BattlePreparationUI>(), "MenuRequested").Target;
                yield return PlayTurns(battle, interruption);
                if (interruption == Interrupt.Retreat)
                {
                    yield return Until(() => Window<MainUI>() != null, "命中后撤退");
                    yield return Click<MainUI>("m_btnPlay");
                }
            }
            yield return Until(() => Window<BattlePreparationUI>() != null && Field<Action>(Window<BattlePreparationUI>(), "MenuRequested") != null, "完整对局准备");
            battle = (ProcedureBattle)Field<Action>(Window<BattlePreparationUI>(), "MenuRequested").Target;
            yield return PlayTurns(battle, Interrupt.None);
        }

        /// <summary>隔离模拟结果与正式对局，避免模拟序号占用后续真实攻击。</summary>
        private static IEnumerator CheckFeedbackEdges(ProcedureBattle battle)
        {
            yield return Click<BattlePreparationUI>("m_btnEnterBattle");
            yield return Until(() => battle.CurrentPhase == BattleFlowPhase.Playing, "输入隔离");
            var runtime = Field<BattleRuntime>(battle, "_runtime");
            var actor = runtime.Session.CurrentCombatUnit;
            var target = runtime.Level.Units.Single(u => u.UnitId == 3);
            var hud = Field<BattleHUDPresenter>(battle, "_hudPresenter");
            var damageText = Field<FloatingCombatTextSystem>(runtime, "_floatingCombatText");
            var damageSummaryOverlay = Field<DamageSummaryOverlay>(runtime, "_damageSummaryOverlay");
            var attackDamage = Field<AttackDamageSummary>(runtime, "_attackDamage");
            var consumedFeedbackIds = Field<System.Collections.Generic.HashSet<int>>(runtime, "_consumedFeedbackIds");
            bool Allows(string method) => (bool)typeof(ProcedureBattle).GetMethod(method, Instance).Invoke(battle, null);
            yield return Click<BattleHUDUI>("_menu");
            yield return Until(() => Field<BattleMenuUI>(battle, "_battleMenu") != null, "战斗菜单");
            Assert.IsFalse(Allows("CanAcceptPointerInput"));
            yield return Click<BattleMenuUI>("m_btnSettings");
            yield return Until(() => Window<SettingsUI>() != null, "设置");
            Assert.IsFalse(Allows("CanAcceptPointerInput"));
            Assert.IsFalse(Allows("CanAcceptCameraInput"));
            typeof(BattleHUDPresenter).GetMethod("OnStandbyRequested", Instance).Invoke(hud, null);
            Assert.AreSame(actor, runtime.Session.CurrentCombatUnit);
            yield return Click<SettingsUI>("m_btnClose");
            yield return Click<BattleMenuUI>("m_btnClose");
            yield return Until(() => Allows("CanAcceptPointerInput"), "菜单关闭后恢复棋盘输入");

            var controller = runtime.InteractionController;
            Assert.IsTrue(controller.SelectBasicAttack());
            controller.CancelActionSelection();
            Assert.IsFalse(controller.CanConfirmSelectedAction);
            Assert.IsFalse(runtime.Session.AttackTargetCombatUnit(actor).IsSuccess);
            Assert.Zero(consumedFeedbackIds.Count);
            Assert.Zero(damageText.Count);
            int durability = target.MechRuntime.CurrentDurability;
            int logs = runtime.Session.ActionLogs.Count;
            var play = typeof(BattleRuntime).GetMethod("PlayAttackResult", Instance);
            var animations = Field<IDictionary>(runtime, "_animations");
            var zero = BattleActionResult.AttackSucceeded(100, actor, target, durability, durability);
            play.Invoke(runtime, new object[] { zero });
            Assert.Zero(damageText.Count);
            yield return Until(() => damageText.Count == 1, "零伤命中");
            Assert.AreEqual("0", Field<string>(Field<IList>(damageText, "_entries")[0], "Content"));
            Assert.IsNull(Field<AnimationStateHandle>(animations[target], "_fullBodyAction"));
            Assert.IsFalse(damageSummaryOverlay.Visible);
            Assert.Zero(attackDamage.Count);
            Assert.Zero(attackDamage.Total);
            yield return Until(() => !runtime.IsPresentingAction && damageText.Count == 0, "零伤动画结束");

            // 只清除本场运行时的标记引用，不改序列或技能资产。
            typeof(BattleRuntime).GetField("_dualSwordHit", Instance).SetValue(runtime, null);
            play.Invoke(runtime, new object[] { BattleActionResult.AttackSucceeded(101, actor, target, 200, 80) });
            Assert.IsNull(Field<object>(runtime, "_pendingHit"));
            Assert.AreEqual(120, attackDamage.Total);
            Assert.AreEqual(1, damageText.Count);
            Assert.AreEqual("120", Field<string>(Field<IList>(damageText, "_entries")[0], "Content"));
            CheckProjections(runtime, damageText, target);
            yield return Until(() => !runtime.IsPresentingAction && damageText.Count == 0, "即时反馈结束");
            play.Invoke(runtime, new object[] { BattleActionResult.AttackSucceeded(102, actor, target, 80, 0) });
            Assert.AreEqual(80, attackDamage.Total);
            Assert.AreEqual(1, attackDamage.Count);
            Assert.AreEqual("80", Field<string>(Field<IList>(damageText, "_entries")[0], "Content"));
            Assert.AreEqual("Common.Death", Field<AnimationStateHandle>(animations[target], "_fullBodyAction").Id.Value);
            Assert.AreEqual(durability, target.MechRuntime.CurrentDurability);
            Assert.AreEqual(logs, runtime.Session.ActionLogs.Count);
            typeof(ProcedureBattle).GetMethod("RestartBattle", Instance).Invoke(battle, null);
        }

        /// <summary>锁定数字年龄，在同一命中快照上检查八档方向和远近极限。</summary>
        private static void CheckProjections(BattleRuntime runtime, FloatingCombatTextSystem damageText, MechStorm.Battle.Units.CombatUnit target)
        {
            var camera = runtime.CameraController;
            var settings = Field<BattleCameraSettings>(camera, "_settings");
            var anchor = runtime.HealthBarAnchors[target].position;
            var renderer = Field<object>(damageText, "_renderer");
            var mesh = Field<Mesh>(renderer, "_mesh");
            camera.SynchronizeActor(target);
            float width = 0;
            foreach (float scroll in new[] { 1000f, -1000f })
            {
                camera.Zoom(scroll);
                Assert.AreEqual(scroll > 0 ? settings.MinDistance : settings.MaxDistance, camera.Distance);
                for (int i = 0; i < 8; i++)
                {
                    camera.Tick(settings.TransitionDuration);
                    damageText.Tick(0);
                    Canvas.ForceUpdateCanvases();
                    var status = UIModule.UIRoot.Find(nameof(BattleUnitOverheadUI));
                    var bar = status.Find($"StatusBarLayer/Nameplate_{target.UnitId}");
                    Assert.IsTrue(bar.gameObject.activeInHierarchy, $"头顶条未显示: {i}/{camera.Distance}");
                    Assert.AreEqual(scroll > 0 ? 1.2f : .85f, bar.localScale.x, .001f);
                    var ui = status.GetComponent<Canvas>().rootCanvas;
                    var position = RectTransformUtility.WorldToScreenPoint(ui.renderMode == RenderMode.ScreenSpaceOverlay ? null : ui.worldCamera, bar.position);
                    var head = runtime.HealthBarAnchors[target].parent.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head);
                    var top = head.position + Vector3.up * runtime.HealthBarAnchors[target].lossyScale.y;
                    Assert.Less(Vector2.Distance(position, runtime.BattleCamera.WorldToScreenPoint((anchor + top) / 2f)), 1f);
                    var screen = runtime.BattleCamera.WorldToScreenPoint(anchor);
                    Assert.Greater(screen.z, 0);
                    var local = ((Vector2)screen - runtime.BattleCamera.pixelRect.center) * (1920f / runtime.BattleCamera.pixelWidth);
                    Assert.AreEqual(12, mesh.vertexCount);
                    if (width == 0) width = mesh.bounds.size.x;
                    Assert.Greater(width, 0);
                    Assert.AreEqual(width, mesh.bounds.size.x, 0.1f);
                    Assert.AreEqual(local.x, mesh.bounds.center.x, 5f);
                    Assert.AreEqual(local.y + 24, mesh.bounds.center.y, 8f);
                    camera.Rotate(1);
                }
            }
        }

        /// <summary>菜单在表现期间禁用，通过流程入口模拟中断。</summary>
        private enum Interrupt { None, BeforeHit, AfterHit, Retreat }

        /// <summary>每场从相同的行动序号开始，旧场的去重状态不能带入新场。</summary>
        private static IEnumerator PlayTurns(ProcedureBattle battle, Interrupt interrupt)
        {
            var statusWindow = (BattleUnitOverheadUI)Window<BattleUnitOverheadUI>();
            var originalBars = statusWindow.transform.Find("StatusBarLayer").Cast<Transform>().ToArray();
            Assert.IsNull(Window<BattleHUDUI>());
            yield return Click<BattlePreparationUI>("m_btnEnterBattle");
            yield return Until(() => battle.CurrentPhase == BattleFlowPhase.Playing, "首回合");
            Assert.AreSame(statusWindow, Window<BattleUnitOverheadUI>());
            CollectionAssert.AreEqual(originalBars, statusWindow.transform.Find("StatusBarLayer").Cast<Transform>().ToArray());
            var runtime = Field<BattleRuntime>(battle, "_runtime");
            var controller = runtime.InteractionController;
            var hud = Field<object>(battle, "_hudPresenter");
            var session = runtime.Session;
            var camera = runtime.CameraController;
            var animations = Field<IDictionary>(runtime, "_animations");
            var damageText = Field<FloatingCombatTextSystem>(runtime, "_floatingCombatText");
            var damageSummaryOverlay = Field<DamageSummaryOverlay>(runtime, "_damageSummaryOverlay");
            var attackDamage = Field<AttackDamageSummary>(runtime, "_attackDamage");
            var consumedFeedbackIds = Field<System.Collections.Generic.HashSet<int>>(runtime, "_consumedFeedbackIds");
            var canvas = Field<BattleHUDUI>(battle, "_hud").Canvas;
            var statusLayer = UIModule.UIRoot.Find(nameof(BattleUnitOverheadUI));
            Assert.AreEqual(runtime.Level.Units.Count, statusLayer.Find("StatusBarLayer").childCount);
            foreach (var unit in runtime.Level.Units)
            {
                var instance = statusLayer.Find($"StatusBarLayer/Nameplate_{unit.UnitId}");
                var apBar = instance.GetComponentInChildren<MechStorm.Presentation.UI.SegmentedSlider>(true);
                Assert.AreEqual(unit.Pilot.MaxActionPoint, apBar.MaxValue);
                Assert.AreEqual(unit.PilotRuntime.CurrentActionPoint, apBar.Value);
            }
            Assert.AreNotEqual(RenderMode.WorldSpace, statusLayer.GetComponent<Canvas>().rootCanvas.renderMode);
            Assert.Less(statusLayer.GetComponent<Canvas>().sortingOrder, canvas.sortingOrder);
            Assert.IsNull(canvas.transform.Find("BattleDamageText"));
            Assert.IsNull(canvas.transform.Find("BattleCombo"));
            var numbers = Field<Mesh>(Field<object>(damageText, "_renderer"), "_mesh");
            var summary = Field<Mesh>(Field<object>(damageSummaryOverlay, "_renderer"), "_mesh");
            Assert.Zero(damageText.Count);
            Assert.Zero(consumedFeedbackIds.Count);
            var damages = new[] { 150, 50, 150, 150 };
            bool releasedWithSummary = false;
            int delayedHits = 0;
            var canInput = Field<Func<bool>>(hud, "_canAcceptInput");
            var confirm = hud.GetType().GetMethod("OnConfirmRequested", Instance);
            var standby = hud.GetType().GetMethod("OnStandbyRequested", Instance);
            var gridClick = controller.GetType().GetMethod("HandleGridClick", Instance);
            var unitClick = controller.GetType().GetMethod("HandleCombatUnitClick", Instance);
            var turns = new (int actor, int x, int y, int target, int skill)[]
            {
                (1, 5, 4, 0, 0), (2, 4, 5, 0, 0), (3, 7, 5, 0, 0), (4, 7, 6, 0, 0),
                (1, 0, 0, 3, 9001), (2, 5, 5, 3, 0), (4, 0, 0, 0, 0),
                (1, 6, 4, 4, 9001), (2, 0, 0, 4, 9001)
            };
            for (int i = 0; i < turns.Length; i++)
            {
                yield return Until(() => canInput() && controller.IsCurrentUnitSelected, "行动 " + i);
                var actor = session.CurrentCombatUnit;
                var (actorId, x, y, targetId, skill) = turns[i];
                Debug.Log($"P1.1 行动 {i + 1}：单位 {actor.UnitId}，目标 {targetId}");
                Assert.AreEqual(actorId, actor.UnitId);
                if (i == 0 && interrupt == Interrupt.None)
                {
                    // 首轮只走位和待机，预留 1 点缺口，仍由正常行动交接触发恢复。
                    Assert.IsTrue(actor.PilotRuntime.TrySpendActionPoint(1));
                }
                if (i == 4)
                {
                    Assert.AreEqual(2, session.CurrentRoundNumber);
                    var popups = statusLayer.Find("PopupLayer");
                    if (interrupt == Interrupt.None)
                    {
                        Assert.AreEqual(actor.Pilot.MaxActionPoint, actor.PilotRuntime.CurrentActionPoint);
                        Field<BattleUnitOverheadPresenter>(battle, "_overheadPresenter").RefreshAll();
                        yield return null;
                        Canvas.ForceUpdateCanvases();
                        var row = (RectTransform)popups.Cast<Transform>().Single(child => child.gameObject.activeInHierarchy);
                        var anchor = (RectTransform)statusLayer.Find($"StatusBarLayer/Nameplate_{actor.UnitId}");
                        Assert.AreEqual(anchor.anchoredPosition, row.anchoredPosition);
                        var label = row.Find("MotionRoot/ContentMask/StatusName").GetComponent("TextMeshProUGUI");
                        var text = (string)label.GetType().GetProperty("text").GetValue(label);
                        StringAssert.Contains("职业天赋", text);
                        StringAssert.Contains("AP", text);
                        StringAssert.Contains("+1 ↑", text);
                        yield return Until(() => !row.gameObject.activeSelf, "职业天赋恢复提示自然结束");
                        Assert.AreEqual(2, popups.childCount, "刷新不能重复创建恢复提示");
                    }
                    else Assert.AreEqual(1, popups.childCount, "满 AP 只保留隐藏模板");
                }
                if (x != 0)
                {
                    var focus = camera.Focus;
                    gridClick.Invoke(controller, new object[] { actor, new GridPoint(x, y) });
                    Assert.IsTrue(runtime.IsPresentingAction, controller.LastRejectionReason);
                    standby.Invoke(hud, null);
                    Assert.AreSame(actor, session.CurrentCombatUnit);
                    var deadline = Time.realtimeSinceStartup + 10;
                    while (runtime.IsPresentingAction)
                    {
                        Assert.IsFalse(canInput());
                        Assert.AreEqual(focus, camera.Focus);
                        Assert.Less(Time.realtimeSinceStartup, deadline, "移动未结束");
                        yield return null;
                    }
                }
                if (targetId == 0)
                {
                    standby.Invoke(hud, null);
                    Assert.AreNotSame(actor, session.CurrentCombatUnit);
                    Assert.IsFalse(runtime.IsPresentingAction);
                    yield return null;
                    continue;
                }
                var target = runtime.Level.Units.Single(unit => unit.UnitId == targetId);
                var bar = statusLayer.Find($"StatusBarLayer/Nameplate_{target.UnitId}");
                var fill = (RectTransform)bar.Find("Durability/BodyFill");
                var parts = (RectTransform)bar.Find("Durability/PartsFill");
                int max = target.Mech.MaxDurability;
                void AssertBar(int expected)
                {
                    Assert.AreEqual(parts.anchorMin.x, parts.anchorMax.x, .00001f, "单部位结算不展示其他部位耐久");
                    Assert.AreEqual((float)expected / max, fill.anchorMax.x, .00001f, $"行动 {i + 1}：目标耐久填充");
                }
                AssertBar(target.MechRuntime.CurrentDurability);
                // 先选技能使用自身射程，普通攻击走先点目标的默认选择。
                if (skill != 0)
                {
                    var action = controller.GetAvailableActions().Single(a => a.Ability?.AbilityId == skill);
                    Assert.IsTrue(controller.SelectAbility(action.Ability, action.RangeSource), controller.LastRejectionReason);
                }
                unitClick.Invoke(controller, new object[] { actor, target });
                Assert.IsTrue(controller.CanConfirmSelectedAction, controller.LastRejectionReason);
                var before = camera.Focus;
                int ap = actor.PilotRuntime.CurrentActionPoint;
                int cost = skill == 0 ? actor.Mech.BasicAttack.ActionPointCost : controller.SelectedAction.Ability.ActionPointCost;
                confirm.Invoke(hud, null);
                var result = controller.LastActionResult;
                Assert.IsTrue(result.IsSuccess);
                Assert.AreEqual(ap - cost, result.ActionPointAfter);
                Assert.AreEqual(result.DurabilityAfter == 0, target.IsDead());
                Assert.IsTrue(runtime.IsPresentingAction);
                Assert.AreEqual(skill, result.AbilityId ?? 0);
                Assert.AreEqual(turns.Length - 1 == i, session.IsBattleEnded);
                confirm.Invoke(hud, null);
                standby.Invoke(hud, null);
                Assert.AreSame(result, controller.LastActionResult);
                var attack = Field<AnimationStateHandle>(animations[actor], "_fullBodyAction");
                var victim = animations[target];
                bool dualSword = attack.Id.Value == "DualSword.Attack01";
                Assert.AreEqual(result.DurabilityAfter.Value, target.MechRuntime.CurrentDurability, "确认时应已完成结算");
                if (dualSword)
                {
                    Assert.IsNull(Field<AnimationStateHandle>(victim, "_fullBodyAction"), "起手不应受击");
                    Assert.Zero(consumedFeedbackIds.Count);
                    Assert.IsFalse(damageSummaryOverlay.Visible);
                    AssertBar(result.DurabilityBefore.Value);
                }
                var player = Field<PlayableAnimationController>(animations[actor], "_player");
                if (interrupt == Interrupt.BeforeHit && dualSword)
                {
                    // 正常菜单在表现中禁用，直接调用相同的流程退出入口以覆盖中断窗口。
                    var root = runtime.UnitRoot;
                    Assert.AreSame(result, Field<object>(Field<object>(runtime, "_pendingHit"), "Item2"));
                    Assert.IsTrue(Field<Delegate>(attack, "MarkerReached").GetInvocationList().Any(d => d.Target == runtime));
                    battle.GetType().GetMethod("RestartBattle", Instance).Invoke(battle, null);
                    Assert.IsNull(Field<object>(runtime, "_pendingHit"));
                    Assert.IsFalse(Field<Delegate>(attack, "MarkerReached")?.GetInvocationList().Any(d => d.Target == runtime) == true);
                    yield return Until(() => root == null && !numbers && !summary && !statusLayer, "命中前重战释放旧模型及反馈");
                    Debug.Log("命中前重战：待处理结果与事件订阅已释放");
                    yield break;
                }
                int markerCount = 0;
                float hitTime = 0;
                void ObserveMarker(AnimationEventRecord record)
                {
                    if (record.State != attack || record.PlayVersion != attack.PlayVersion || record.Marker.Id != "Hit") return;
                    markerCount++;
                    hitTime = record.Marker.Time;
                }
                player.EventQueue.EventReceived += ObserveMarker;
                if (dualSword && delayedHits == 0)
                {
                    // Play 会重置播放头，先采样起始姿势，再用一次大步长跨过命中点和片尾。
                    player.Evaluate(0f);
                    Assert.Zero(markerCount);
                    Assert.Less(attack.Time, .6f);
                    player.Evaluate(attack.Length + .05f);
                    Assert.IsTrue(attack.IsComplete, $"跨帧求值未到片尾：{attack.Time}/{attack.Length}，状态 {attack.PlaybackState}");
                    Assert.AreEqual(1, markerCount, $"{attack.Id.Value} 播放至 {attack.Time}，未正确派发 Hit");
                    Assert.IsNotNull(Field<AnimationStateHandle>(victim, "_fullBodyAction"));
                    AssertBar(result.DurabilityAfter.Value);
                }
                AnimationStateHandle impact = null;
                float observedHit = 0;
                float previousImpactTime = 0;
                float limit = Time.realtimeSinceStartup + 10;
                while (runtime.IsPresentingAction)
                {
                    var current = Field<AnimationStateHandle>(victim, "_fullBodyAction");
                    if (current != null)
                    {
                        if (impact == null)
                        {
                            impact = current;
                            observedHit = Time.unscaledTime;
                            int expected = damages[delayedHits];
                            Assert.AreEqual(expected, result.DurabilityBefore - result.DurabilityAfter);
                            ((BattleHUDPresenter)hud).RefreshIfChanged(true);
                            runtime.GetType().GetMethod("PlayAttackResult", Instance).Invoke(runtime, new object[] { result });
                            Assert.AreEqual(1, consumedFeedbackIds.Count);
                            Assert.AreEqual(1, attackDamage.Count);
                            Assert.AreEqual(expected, attackDamage.Total);
                            Assert.IsTrue(damageSummaryOverlay.Visible && summary.vertexCount == (1 + expected.ToString().Length) * 4);
                            Assert.AreEqual(1, damageText.Count);
                            Assert.AreEqual(expected.ToString(), Field<string>(Field<IList>(damageText, "_entries")[0], "Content"));
                            Assert.AreEqual(expected.ToString().Length * 4, numbers.vertexCount);
                            if (interrupt == Interrupt.AfterHit || interrupt == Interrupt.Retreat)
                            {
                                var root = runtime.UnitRoot;
                                string method = interrupt == Interrupt.Retreat ? "ReturnToMain" : "RestartBattle";
                                battle.GetType().GetMethod(method, Instance).Invoke(battle, null);
                                Assert.Zero(damageText.Count);
                                Assert.IsNull(runtime.Session);
                                yield return Until(() => !root && !numbers && !summary, "命中后中断释放反馈");
                                yield break;
                            }
                            Assert.AreEqual(result.DurabilityAfter == 0 ? "Common.Death" : "Common.Hit", impact.Id.Value);
                            if (dualSword)
                            {
                                Assert.AreEqual(1, markerCount);
                                Assert.AreEqual(.6f, hitTime, .00001f);
                                Assert.GreaterOrEqual(attack.Time, hitTime);
                                delayedHits++;
                            }
                            Debug.Log($"命中 {attack.Id.Value} @ {attack.Time:F3}s → {impact.Id.Value}，耐久 {result.DurabilityBefore} → {result.DurabilityAfter}");
                        }
                        Assert.AreSame(impact, current);
                        Assert.GreaterOrEqual(current.Time, previousImpactTime, "受击动作不应重播");
                        previousImpactTime = current.Time;
                    }
                    AssertBar(impact == null ? result.DurabilityBefore.Value : result.DurabilityAfter.Value);
                    Assert.IsFalse(canInput());
                    Assert.AreEqual(BattleFlowPhase.Playing, battle.CurrentPhase);
                    Assert.AreEqual(before, camera.Focus);
                    Assert.IsFalse(GameModule.UI.HasWindow<BattleResultUI>());
                    Assert.Less(Time.realtimeSinceStartup, limit, "攻击未结束");
                    yield return null;
                }
                player.EventQueue.EventReceived -= ObserveMarker;
                if (dualSword) Assert.AreEqual(1, markerCount, "复用动画状态不应重复派发 Hit");
                Assert.IsNotNull(impact, "未播放受击或死亡");
                AssertBar(result.DurabilityAfter.Value);
                Assert.IsTrue(attack.IsComplete, "攻击未完成便已放行");
                Assert.IsTrue(impact.IsComplete, "受击或死亡未完成便已放行");
                if (session.IsBattleEnded)
                {
                    Assert.IsFalse(damageSummaryOverlay.Visible);
                    Assert.Zero(damageText.Count);
                    Assert.GreaterOrEqual(Time.unscaledTime - observedHit, 1.44f, "最后一击的统计未完整保留和淡出");
                }
                else releasedWithSummary |= damageSummaryOverlay.Visible;
            }
            Assert.IsTrue(releasedWithSummary, "普通行动不应等待汇总消失");
            Assert.AreEqual(4, delayedHits, "两台机兵各复用两次双剑攻击");
            yield return Until(() => battle.CurrentPhase == BattleFlowPhase.Result && Window<BattleResultUI>() != null, "结算");
            var stats = Field<BattleStatisticsReport>(battle, "_statisticsReport").Units.OrderBy(u => u.UnitId).ToArray();
            CollectionAssert.AreEqual(new[] { 300, 200, 0, 0 }, stats.Select(u => u.DamageDealt));
            CollectionAssert.AreEqual(new[] { 0, 0, 200, 300 }, stats.Select(u => u.DamageTaken));
            CollectionAssert.AreEqual(new[] { 0, 2, 0, 0 }, stats.Select(u => u.KillCount));
            var finalRoot = runtime.UnitRoot;
            yield return Click<BattleResultUI>("_backgroundButton", "ExitRequested");
            yield return Until(() => Window<MainUI>() != null && finalRoot == null && !numbers && !summary && !statusLayer, "胜利返回");
        }
    }
}
