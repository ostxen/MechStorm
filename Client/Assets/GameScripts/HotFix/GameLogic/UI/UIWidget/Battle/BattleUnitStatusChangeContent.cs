using UnityEngine;

namespace GameLogic
{
    /// <summary>区分表现资源，不参与战斗资源结算。</summary>
    public enum PopupResource { PP, AP }

    /// <summary>一次入队只对应一条，值为已提交结果的快照。</summary>
    internal readonly struct BattleUnitStatusChangeContent
    {
        /// <summary>状态名称或资源来源。</summary>
        public readonly string Title;
        /// <summary>可选状态图标。</summary>
        public readonly Sprite Icon;
        /// <summary>空值表示非资源条。</summary>
        public readonly PopupResource? Resource;
        /// <summary>单种资源的有符号变化量。</summary>
        public readonly int Delta;
        /// <summary>空值表示不显示数值。</summary>
        public readonly int? Before;
        /// <summary>空值表示数值固定。</summary>
        public readonly int? After;

        /// <summary>入队时冻结表现数据。</summary>
        public BattleUnitStatusChangeContent(string title, Sprite icon, int? before = null, int? after = null, PopupResource? resource = null, int delta = 0)
        {
            Title = title;
            Icon = icon;
            Resource = resource;
            Delta = delta;
            Before = before;
            After = after;
        }
    }
}
