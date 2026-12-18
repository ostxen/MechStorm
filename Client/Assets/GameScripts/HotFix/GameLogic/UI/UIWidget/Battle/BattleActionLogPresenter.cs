#if UNITY_EDITOR || DEVELOPMENT_BUILD
using MechStorm.TransientNotifications.Debugging;
using System.Collections.Generic;
using MechStorm.Battle.Actions;

namespace GameLogic
{
    /// <summary>将已确认的战斗操作翻译成文本，不负责创建 UI。</summary>
    internal sealed class BattleActionLogPresenter
    {
        /// <summary>会话追加的稳定快照。</summary>
        private readonly IReadOnlyList<BattleActionLog> _logs;
        /// <summary>独立的文本通道。</summary>
        private readonly DebugTransientNotificationFeed _feed;
        /// <summary>下次读取位置，关闭期间的历史不补播。</summary>
        private int _cursor;
        /// <summary>本窗口内的开关。</summary>
        private bool _enabled;

        /// <summary>宿主提供本场日志和输出目标。</summary>
        public BattleActionLogPresenter(IReadOnlyList<BattleActionLog> logs, DebugTransientNotificationFeed feed)
        {
            _logs = logs;
            _feed = feed;
        }

        /// <summary>关闭时清屏，再次开启从当前日志尾部读取。</summary>
        public void Toggle()
        {
            _enabled = !_enabled;
            _feed.Clear();
            _cursor = _logs.Count;
            if (_enabled) _feed.Enqueue("操作回显已开启  ·  F8 关闭", 2);
        }

        /// <summary>使用独立时间，一帧多条操作按日志顺序显示。</summary>
        public void Update(float delta)
        {
            if (!_enabled) return;
            _feed.Tick(delta);
            while (_cursor < _logs.Count) _feed.Enqueue(Describe(_logs[_cursor++]), 6);
        }

        /// <summary>操作回显只读快照，避免从当前机兵位置推断之前的操作。</summary>
        private static string Describe(BattleActionLog log)
        {
            string actor = $"机兵 {log.ActorUnitId}";
            if (!log.IsSuccess) return $"{actor}  {log.ActionType} 失败：{log.FailureReason}";
            return log.ActionType switch
            {
                BattleActionType.Move => $"{actor}  移动 {log.PositionBefore} → {log.PositionAfter}",
                BattleActionType.SelectUnit => $"切换操作机兵  {log.ActorUnitId} → {log.NextUnitId}",
                BattleActionType.Attack => $"{actor}  攻击机兵 {log.TargetUnitId}",
                BattleActionType.UseAbility => $"{actor}  使用技能 {log.AbilityId}，目标 {log.TargetUnitId}",
                BattleActionType.EndUnitAction => $"{actor}  结束行动",
                BattleActionType.EndFactionTurn => $"{log.FactionBefore}  结束阵营回合",
                _ => log.ActionType.ToString()
            };
        }
    }
}
#endif
