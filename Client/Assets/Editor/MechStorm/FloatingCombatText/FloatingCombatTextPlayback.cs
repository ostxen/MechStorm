using MechStorm.Presentation.Config;
using System;
using System.Collections.Generic;
using MechStorm.Presentation.FloatingCombatText;
using MechStorm.Presentation.DamageSummary;
using UnityEngine;

namespace MechStorm.DamageText.Editor
{
    /// <summary>一次播放对应一次模拟行动，记录编号只在该行动内唯一。</summary>
    public sealed class FloatingCombatTextPlayback
    {
        /// <summary>仅用于编辑器模拟，不作为战斗结算协议。</summary>
        public enum Feedback { Damage, Healing, Miss, Dodge }

        public enum EmphasisMode { Off, All, FixedGap, Probability }

        public readonly struct Record
        {
            public readonly int Id, Hit, Target, Value;
            public readonly Feedback Kind;

            public Record(int id, int hit, int target, int value, Feedback kind = Feedback.Damage)
            {
                Id = id;
                Hit = hit;
                Target = target;
                Value = value;
                Kind = kind;
            }
        }

        private readonly FloatingCombatTextSystem _floatingCombatText;
        private readonly FloatingCombatTextStyles _styles;
        private readonly DamageSummaryOverlay _damageSummaryOverlay;
        /// <summary>只累计模拟中的实际正伤害。</summary>
        private readonly AttackDamageSummary _attackDamage = new();
        /// <summary>拖动重播时重置，重复投递不占用新的播放位置。</summary>
        private readonly HashSet<int> _consumedFeedbackIds = new();
        private IReadOnlyList<Record> _records = Array.Empty<Record>();
        private int _next, _columns, _rows;
        /// <summary>混合播放时治疗、闪避和 MISS 不占用伤害强调间隔。</summary>
        private int _damageOrdinal;
        private double _time, _interval;
        private EmphasisMode _emphasis;
        private int _gap;
        private readonly System.Random _random = new();
        private bool[] _rolls = Array.Empty<bool>();

        public int Generated { get; private set; }
        public int Active => _floatingCombatText.Count;
        public int Retired { get; private set; }
        public int Peak { get; private set; }
        public int Duplicates { get; private set; }
        public int Lost => _consumedFeedbackIds.Count - Generated;
        public int Combo => _attackDamage.Count;
        public long Total => _attackDamage.Total;
        public bool ShowingSummary => _damageSummaryOverlay.Visible;
        public bool Running => _next < _records.Count || Active != 0;
        /// <summary>以模拟秒而不是墙钟时间标注命中，变速时游标不跳动。</summary>
        public double Time => _time;
        public double LastHit => _records.Count == 0 ? 0 : _records[_records.Count - 1].Hit * _interval;
        public double LocalEnd => LastHit + (_styles.Trajectory.Path == FloatingCombatTextPath.Stages
            ? _styles.Trajectory.Duration : Mathf.Max(Mathf.Max(_styles.Normal.Duration, _styles.Emphasis.Duration),
                Mathf.Max(_styles.Healing.Duration, Mathf.Max(_styles.Miss.Duration, _styles.Dodge.Duration))));

        public FloatingCombatTextPlayback(FloatingCombatTextSystem floatingCombatText, FloatingCombatTextStyles styles, DamageSummaryOverlay damageSummaryOverlay)
        {
            _floatingCombatText = floatingCombatText;
            _styles = styles;
            _damageSummaryOverlay = damageSummaryOverlay;
        }

        /// <summary>记录按命中先后排列，允许目标提前退出或同一时点有多条记录。</summary>
        public void Start(IReadOnlyList<Record> records, int targets, double interval, EmphasisMode emphasis = EmphasisMode.Off, int gap = 1, int probability = 20)
        {
            if (targets < 1 || interval < 0 || double.IsNaN(interval) || double.IsInfinity(interval)) throw new ArgumentException("目标数或间隔无效");
            int previous = -1;
            foreach (var record in records)
            {
                if (record.Hit < 0 || record.Hit < previous || record.Value < 0 || record.Target < 0 || record.Target >= targets)
                    throw new ArgumentException("记录必须按命中排序，且目标与数值有效。", nameof(records));
                previous = record.Hit;
            }
            Clear();
            _columns = Mathf.CeilToInt(Mathf.Sqrt(targets));
            _rows = (targets + _columns - 1) / _columns;
            _records = records;
            _interval = interval;
            _emphasis = emphasis;
            _gap = gap;
            // 每轮只抽一次，按去重后的顺序取值，拖动时间轴或编辑轨迹时复用。
            if (emphasis == EmphasisMode.Probability)
            {
                if (_rolls.Length < records.Count) _rolls = new bool[records.Count];
                for (int i = 0; i < records.Count; i++) _rolls[i] = _random.Next(100) < probability;
            }
            _styles.Trajectory.Rebuild();
            Advance(0);
        }

        /// <summary>从同一份输入重建局部寿命、方向序列和已到达的统计，不调用正式战斗。</summary>
        public void Seek(double time, double speed = 1)
        {
            if (time < 0 || !double.IsFinite(time)) throw new ArgumentOutOfRangeException(nameof(time));
            if (speed <= 0 || !double.IsFinite(speed)) throw new ArgumentOutOfRangeException(nameof(speed));
            ResetPlayback();
            PlayUntil(time, speed);
        }

        public void Advance(double seconds, double speed = 1)
        {
            if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (speed <= 0 || !double.IsFinite(speed)) throw new ArgumentOutOfRangeException(nameof(speed));
            PlayUntil(_time + seconds * speed, speed);
        }

        /// <summary>拖动和自然播放共用命中时点的边界条件。</summary>
        private void PlayUntil(double end, double speed)
        {
            // 跨帧先推进已存在的数字到命中时点，不能让新数字消耗整帧的时间。
            while (_next < _records.Count && _records[_next].Hit * _interval <= end)
            {
                var record = _records[_next++];
                double at = record.Hit * _interval;
                if (at > _time) AdvanceTo(at, speed);
                if (!_consumedFeedbackIds.Add(record.Id))
                {
                    Duplicates++;
                    continue;
                }
                int row = record.Target / _columns;
                int col = record.Target % _columns;
                var position = new Vector3((col - (_columns - 1) * 0.5f) * Mathf.Min(145, 780f / _columns),
                    ((_rows - 1) * 0.5f - row) * Mathf.Min(85, 360f / _rows) - 50);
                int before = Active;
                switch (record.Kind)
                {
                    case Feedback.Damage:
                        int ordinal = ++_damageOrdinal;
                        bool emphasized = _emphasis switch
                        {
                            EmphasisMode.All => true,
                            EmphasisMode.FixedGap => _gap > 0 && ordinal % (_gap + 1) == 0,
                            EmphasisMode.Probability => _rolls[ordinal - 1],
                            _ => false
                        };
                        _floatingCombatText.ShowNumber(record.Value, position, emphasized ? _styles.Emphasis : _styles.Normal);
                        if (_attackDamage.Add(record.Value)) _damageSummaryOverlay.Show(_attackDamage.Count, _attackDamage.Total);
                        break;
                    case Feedback.Healing:
                        _floatingCombatText.ShowNumber(record.Value, position, _styles.Healing);
                        break;
                    case Feedback.Miss:
                        _floatingCombatText.ShowText("MISS", position, _styles.Miss);
                        break;
                    case Feedback.Dodge:
                        _floatingCombatText.ShowText("闪避", position, _styles.Dodge);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(record.Kind));
                }
                Generated += Active - before;
                Peak = Math.Max(Peak, Active);
            }
            if (_next == _records.Count) _damageSummaryOverlay.EndAttack();
            AdvanceTo(end, speed);
        }

        private void AdvanceTo(double time, double speed)
        {
            int before = Active;
            _damageSummaryOverlay.Tick((float)((time - _time) / speed));
            _floatingCombatText.Tick((float)(time - _time));
            Retired += before - Active;
            _time = time;
        }

        public void Clear()
        {
            _records = Array.Empty<Record>();
            ResetPlayback();
        }

        private void ResetPlayback()
        {
            _floatingCombatText.Clear();
            _consumedFeedbackIds.Clear();
            _attackDamage.Reset();
            _damageSummaryOverlay.Clear();
            _time = 0;
            _next = _damageOrdinal = Generated = Retired = Peak = Duplicates = 0;
        }
    }
}
