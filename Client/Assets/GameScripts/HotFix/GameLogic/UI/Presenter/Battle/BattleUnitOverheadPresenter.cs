using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using MechStorm.Battle.Actions;
using MechStorm.Battle.Units;
using MechStorm.Presentation.Config;
using MechStorm.Runtime;
using UnityEngine;

namespace GameLogic
{
    /// <summary>把本场确认的状态和行动结果转换成铭牌与飘条显示请求。</summary>
    public sealed class BattleUnitOverheadPresenter : IDisposable
    {
        /// <summary>提供权威状态和命中表现时机。</summary>
        private readonly BattleRuntime _runtime;
        /// <summary>从准备到离场复用同一个头顶窗口。</summary>
        private readonly BattleUnitOverheadUI _view;
        /// <summary>恢复提示独立消费结算记录，不与调试回显共享游标。</summary>
        private int _nextRecoveryLog;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>只在开发环境使用的操作日志适配器。</summary>
        private BattleActionLogPresenter _actionLogPresenter;
#endif

        /// <summary>绑定当前对局，跳过窗口创建前的历史记录。</summary>
        internal BattleUnitOverheadPresenter(BattleRuntime runtime, BattleUnitOverheadUI view)
        {
            _runtime = runtime;
            _view = view;
            _nextRecoveryLog = runtime.Session.ActionLogs.Count;
        }

        /// <summary>首帧数据就绪后再开启投影和战斗事件订阅。</summary>
        internal async UniTask InitializeAsync(BattleCameraSettings settings, CancellationToken cancellationToken)
        {
            var anchors = _runtime.HealthBarAnchors;
            var bindings = new List<(int unitId, CombatFaction faction, Transform anchor)>(anchors.Count);
            foreach (var pair in anchors)
                bindings.Add((pair.Key.UnitId, _runtime.Session.GetCombatUnitFaction(pair.Key), pair.Value));

            await _view.InitializeAsync(bindings, _runtime.BattleCamera, _runtime.CameraController, settings, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            RefreshAll();
            _view.BeginProjection();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_view.DebugFeed != null)
            {
                _actionLogPresenter = new BattleActionLogPresenter(_runtime.Session.ActionLogs, _view.DebugFeed);
                _view.DebugToggleRequested += _actionLogPresenter.Toggle;
                _view.DebugUpdated += _actionLogPresenter.Update;
            }
#endif
            _runtime.UnitHit += Refresh;
            _runtime.UnitStatusChanged += RefreshAll;
        }

        /// <summary>行动切换时同步本场所有铭牌，不重播飘条。</summary>
        public void RefreshAll()
        {
            foreach (var unit in _runtime.HealthBarAnchors.Keys) Refresh(unit);
        }

        /// <summary>逻辑先扣血，命中前只更新行动点与行动标记。</summary>
        private void Refresh(CombatUnit unit)
        {
            if (unit != _runtime.PendingHitTarget)
                _view.ShowDurability(unit.UnitId, unit.MechRuntime.CurrentDurability, unit.Mech.MaxDurability);
            _view.ShowActionPoints(unit.UnitId, unit.PilotRuntime.CurrentActionPoint, unit.Pilot.MaxActionPoint,
                _runtime.Session.HasUnitActed(unit));
        }

        /// <summary>在行动表现及阵营提示结束后，按结算顺序播放实际恢复量。</summary>
        internal void PresentActionPointRecoveries()
        {
            var session = _runtime.Session;
            var logs = session.ActionLogs;
            while (_nextRecoveryLog < logs.Count)
            {
                var log = logs[_nextRecoveryLog++];
                // 切换未行动机兵的记录没有回合字段，沿用当前阵营回合。
                if ((log.RoundNumberAfter ?? session.CurrentRoundNumber) < 2 || !log.IsSuccess ||
                    log.NextUnitId is not int unitId || log.ActionPointAfter - log.ActionPointBefore is not int delta || delta <= 0)
                    continue;

                if (log.ChangeTypes.Contains(BattleActionChangeType.ActionPointRestored))
                    _view.ShowResourcePopup(unitId, "职业天赋", PopupResource.AP, delta);
            }
        }

        /// <summary>窗口和运行时释放之前断开本场的订阅。</summary>
        public void Dispose()
        {
            _runtime.UnitHit -= Refresh;
            _runtime.UnitStatusChanged -= RefreshAll;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_actionLogPresenter != null)
            {
                _view.DebugToggleRequested -= _actionLogPresenter.Toggle;
                _view.DebugUpdated -= _actionLogPresenter.Update;
            }
#endif
        }
    }
}
