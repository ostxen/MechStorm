using MechStorm.TransientNotifications.Core;
using MechStorm.TransientNotifications.Presentation;
using System.Collections.Generic;
using UnityEngine;

namespace GameLogic
{
    /// <summary>同一单位串行入场，所有单位共用窗口内的空闲飘条。</summary>
    public sealed class BattleUnitStatusChangeFeed
    {
        /// <summary>飘条所属窗口。</summary>
        private readonly UIBase _owner;
        /// <summary>窗口内的隐藏模板。</summary>
        private readonly GameObject _template;
        /// <summary>本场共享的动画参数。</summary>
        private readonly BattleUnitStatusChangeStyle _style;
        /// <summary>跨单位复用的实例。</summary>
        private readonly Stack<BattleUnitStatusChangePopup> _free = new();
        /// <summary>按机兵分开的播放队列。</summary>
        private readonly Dictionary<RectTransform, UnitStatusChangeFeed> _lanes = new();

        /// <summary>按机兵向上堆叠，同窗口共享显示实例。</summary>
        private sealed class UnitStatusChangeFeed : StackedTransientNotificationPresenter<BattleUnitStatusChangeContent, BattleUnitStatusChangePopup>
        {
            /// <summary>机兵间共享的样式和实例池。</summary>
            private readonly BattleUnitStatusChangeFeed _battleFeed;

            /// <summary>上推与新条展开同步。</summary>
            public UnitStatusChangeFeed(BattleUnitStatusChangeFeed battleFeed) : base(battleFeed._style.MaxVisible, battleFeed._style.Interval,
                TransientNotificationStackDirection.Up, battleFeed._style.Spacing, battleFeed._style.Expand) => _battleFeed = battleFeed;

            /// <summary>跨机兵复用时重新绑定数据和首条扫光。</summary>
            protected override BattleUnitStatusChangePopup AcquireView(BattleUnitStatusChangeContent content, bool first)
            {
                var view = _battleFeed._free.Count > 0 ? _battleFeed._free.Pop()
                    : _battleFeed._owner.CreateWidgetByPrefab<BattleUnitStatusChangePopup>(_battleFeed._template, _battleFeed._template.transform.parent, false);
                view.Bind(content, first, _battleFeed._style);
                return view;
            }

            /// <summary>条目自身的上飘与通道堆叠各自采样。</summary>
            protected override void ApplyViewState(BattleUnitStatusChangePopup popup, int index, float offset) => popup.Sample(GetElapsedTime(index), offset, _battleFeed._style);

            /// <summary>只回池，实例仍归窗口所有。</summary>
            protected override void ReleaseView(BattleUnitStatusChangePopup popup)
            {
                popup.Recycle();
                _battleFeed._free.Push(popup);
            }
        }

        /// <summary>用于预览循环判断，待播条目也算未结束。</summary>
        public bool IsIdle
        {
            get
            {
                foreach (var lane in _lanes.Values)
                    if (!lane.IsIdle) return false;
                return true;
            }
        }

        /// <summary>使用所属窗口的模板和配置。</summary>
        public BattleUnitStatusChangeFeed(UIBase owner, GameObject template, BattleUnitStatusChangeStyle style)
        {
            _owner = owner;
            _template = template;
            _style = style;
        }

        /// <summary>只接收已确认发生的状态，不从耐久或 HUD 刷新推断。</summary>
        public void Enqueue(RectTransform bar, string title, Sprite icon = null)
        {
            if (string.IsNullOrWhiteSpace(title)) return;
            Enqueue(bar, new BattleUnitStatusChangeContent(title, icon));
        }

        /// <summary>不传新值时保持初始值。</summary>
        public void EnqueueValue(RectTransform bar, string title, int before, int? after = null, Sprite icon = null)
        {
            if (!string.IsNullOrWhiteSpace(title)) Enqueue(bar, new BattleUnitStatusChangeContent(title, icon, before, after));
        }

        /// <summary>零变化不占入场间隔。</summary>
        public void EnqueueResource(RectTransform bar, string source, PopupResource resource, int delta)
        {
            if (delta != 0) Enqueue(bar, new BattleUnitStatusChangeContent(source, null, resource: resource, delta: delta));
        }

        /// <summary>仅供等长、同帧入队的预览批次使用，时长由实际调度规则决定。</summary>
        public static double CalculateBatchDuration(BattleUnitStatusChangeStyle style, int count)
        {
            return TransientNotificationScheduler<BattleUnitStatusChangeContent>.CalculateBatchDuration(count, style.Duration, style.MaxVisible, style.Interval);
        }

        /// <summary>所有样式共用同一条单位队列。</summary>
        private void Enqueue(RectTransform bar, BattleUnitStatusChangeContent content)
        {
            if (!_lanes.TryGetValue(bar, out var lane)) _lanes.Add(bar, lane = new UnitStatusChangeFeed(this));
            lane.Enqueue(content, _style.Duration);
        }

        /// <summary>预览跳转与正式战斗共用通道时钟。</summary>
        public void Tick(double delta)
        {
            foreach (var lane in _lanes.Values) lane.Tick(delta);
        }

        /// <summary>投影到对应机兵，不推进时间。</summary>
        public void Project()
        {
            foreach (var pair in _lanes)
                for (int i = 0; i < pair.Value.Count; i++) pair.Value[i].View.Project(pair.Key);
        }

        /// <summary>重播或离场时清空所有机兵的通道。</summary>
        public void Clear()
        {
            foreach (var lane in _lanes.Values) lane.Clear();
            _lanes.Clear();
        }
    }
}
