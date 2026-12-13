using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using GameLogic;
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
            yield return Click<BattlePreparationUI>("m_btnEcs");
            yield return Click<BattleMenuUI>("m_btnRestart", "RestartRequested");
            Assert.IsNull(previous.Session, "重战应释放旧会话");
            yield return Until(() => battle.CurrentPhase == BattleFlowPhase.Preparation && oldRoot == null, "重战");
            var fresh = Field<BattleRuntime>(battle, "_runtime");
            Assert.AreNotSame(previous, fresh);
            Assert.IsFalse(fresh.IsPresentingAction || fresh.Session.IsBattleEnded);
            var newRoot = fresh.UnitRoot;
            yield return Click<BattlePreparationUI>("m_btnEcs");
            yield return Click<BattleMenuUI>("m_btnRetreat", "ExitRequested");
            yield return Until(() => Window<MainUI>() != null && newRoot == null, "撤退");
            yield return Click<MainUI>("m_btnPlay");
            yield return Until(() => Window<BattlePreparationUI>() != null && Field<Action>(Window<BattlePreparationUI>(), "MenuRequested") != null, "重新出战");
            battle = (ProcedureBattle)Field<Action>(Window<BattlePreparationUI>(), "MenuRequested").Target;
            yield return PlayTurns(battle, true);
            yield return Until(() => Window<BattlePreparationUI>() != null && Field<Action>(Window<BattlePreparationUI>(), "MenuRequested") != null, "中断后重新准备");
            battle = (ProcedureBattle)Field<Action>(Window<BattlePreparationUI>(), "MenuRequested").Target;
            yield return PlayTurns(battle, false);
        }

        /// <summary>先在第一次攻击起手后强制重战，再独立运行完整对局。</summary>
        private static IEnumerator PlayTurns(ProcedureBattle battle, bool interrupt)
        {
            yield return Click<BattlePreparationUI>("m_btnEnterBattle");
            yield return Until(() => battle.CurrentPhase == BattleFlowPhase.Playing, "首回合");
            var runtime = Field<BattleRuntime>(battle, "_runtime");
            var controller = runtime.InteractionController;
            var hud = Field<object>(battle, "_hudPresenter");
            var session = runtime.Session;
            var camera = runtime.CameraController;
            var animations = Field<IDictionary>(runtime, "_animations");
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
                var bar = runtime.HealthBarAnchors[target].Find("UnitHealthBarCanvas");
                var value = bar.Find("ValueText").GetComponent<UnityEngine.UI.Text>();
                var fill = bar.Find("Background/Fill");
                int max = target.Mech.MaxDurability;
                void AssertBar(int expected)
                {
                    Assert.AreEqual($"{expected}/{max}", value.text, $"行动 {i + 1}：目标耐久文本");
                    Assert.AreEqual((float)expected / max, fill.localScale.x, .00001f, $"行动 {i + 1}：目标耐久填充");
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
                confirm.Invoke(hud, null);
                var result = controller.LastActionResult;
                Assert.IsTrue(result.IsSuccess);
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
                    AssertBar(result.DurabilityBefore.Value);
                }
                var player = Field<PlayableAnimationController>(animations[actor], "_player");
                if (interrupt && dualSword)
                {
                    // 正常菜单在表现中禁用，直接调用相同的流程退出入口以覆盖中断窗口。
                    var root = runtime.UnitRoot;
                    Assert.AreSame(result, Field<object>(Field<object>(runtime, "_pendingHit"), "Item2"));
                    Assert.IsTrue(Field<Delegate>(attack, "MarkerReached").GetInvocationList().Any(d => d.Target == runtime));
                    battle.GetType().GetMethod("RestartBattle", Instance).Invoke(battle, null);
                    Assert.IsNull(Field<object>(runtime, "_pendingHit"));
                    Assert.IsFalse(Field<Delegate>(attack, "MarkerReached")?.GetInvocationList().Any(d => d.Target == runtime) == true);
                    yield return Until(() => root == null, "命中前重战释放旧模型");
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
                            Assert.AreEqual(result.DurabilityAfter == 0 ? "Common.Death" : "Common.Hit", impact.Id.Value);
                            if (dualSword)
                            {
                                Assert.AreEqual(1, markerCount);
                                Assert.AreEqual(.6f, hitTime, .00001f);
                                Assert.GreaterOrEqual(attack.Time, hitTime);
                                delayedHits++;
                            }
                            Debug.Log($"命中 {attack.Id.Value} @ {attack.Time:F3}s → {impact.Id.Value}，耐久 {result.DurabilityBefore} → {value.text}");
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
            }
            Assert.AreEqual(4, delayedHits, "两台机兵各复用两次双剑攻击");
            yield return Until(() => battle.CurrentPhase == BattleFlowPhase.Result && Window<BattleResultUI>() != null, "结算");
            var finalRoot = runtime.UnitRoot;
            yield return Click<BattleResultUI>("_backgroundButton", "ExitRequested");
            yield return Until(() => Window<MainUI>() != null && finalRoot == null, "胜利返回");
        }
    }
}
