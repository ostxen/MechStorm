namespace MechStorm.Presentation.DamageSummary
{
    /// <summary>单次攻击跨目标的反馈统计，只接收已去重的实际伤害，不参与伤害结算。</summary>
    public sealed class AttackDamageSummary
    {
        /// <summary>实际造成正伤害的次数。</summary>
        public int Count { get; private set; }
        /// <summary>多段攻击累计值可能超出单条伤害的整数范围。</summary>
        public long Total { get; private set; }

        /// <summary>开始下一次攻击或预览回放。</summary>
        public void Reset()
        {
            Count = 0;
            Total = 0;
        }

        /// <summary>是否需要刷新汇总，不影响局部零伤害反馈。</summary>
        public bool Add(int damage)
        {
            if (damage < 0) throw new System.ArgumentOutOfRangeException(nameof(damage));
            if (damage == 0) return false;
            Count++;
            Total += damage;
            return true;
        }
    }
}
