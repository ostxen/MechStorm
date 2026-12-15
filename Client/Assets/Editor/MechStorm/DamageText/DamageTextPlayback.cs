using System;
using System.Collections.Generic;
using MechStorm.Presentation.Units;
using UnityEngine;

namespace MechStorm.DamageText.Editor
{
    /// <summary>一次播放对应一次模拟行动，记录编号只在该行动内唯一。</summary>
    public sealed class DamageTextPlayback
    {
        public enum EmphasisMode { Off, All, FixedGap, Probability }

        public readonly struct Record
        {
            public readonly int Id, Hit, Target, Damage;

            public Record(int id, int hit, int target, int damage)
            {
                Id = id;
                Hit = hit;
                Target = target;
                Damage = damage;
            }
        }

        private readonly DamageTextPresenter _damageText;
        private readonly DamageTextStyles _styles;
        private readonly DamageSummaryPresenter _damageSummary;
        private IReadOnlyList<Record> _records = Array.Empty<Record>();
        private int _next, _columns, _rows;
        private double _time, _interval;
        private EmphasisMode _emphasis;
        private int _gap;
        private readonly System.Random _random = new();
        private bool[] _rolls = Array.Empty<bool>();

        public int Generated { get; private set; }
        public int Active => _damageText.Count;
        public int Retired { get; private set; }
        public int Peak { get; private set; }
        public int Duplicates { get; private set; }
        public int Lost => _damageSummary.Consumed - Generated;
        public int Combo => _damageSummary.Count;
        public long Total => _damageSummary.Total;
        public bool ShowingSummary => _damageSummary.Visible;
        public bool Running => _next < _records.Count || Active != 0;
        /// <summary>以模拟秒而不是墙钟时间标注命中，变速时游标不跳动。</summary>
        public double Time => _time;
        public double LastHit => _records.Count == 0 ? 0 : _records[_records.Count - 1].Hit * _interval;
        public double LocalEnd => LastHit + (_styles.Trajectory.Path == DamageTextPath.Stages
            ? _styles.Trajectory.Duration : Mathf.Max(_styles.Normal.Duration, _styles.Emphasis.Duration));

        public DamageTextPlayback(DamageTextPresenter damageText, DamageTextStyles styles, DamageSummaryPresenter damageSummary)
        {
            _damageText = damageText;
            _styles = styles;
            _damageSummary = damageSummary;
        }

        /// <summary>记录按命中先后排列，允许目标提前退出或同一时点有多条记录。</summary>
        public void Start(IReadOnlyList<Record> records, int targets, double interval, EmphasisMode emphasis = EmphasisMode.Off, int gap = 1, int probability = 20)
        {
            if (targets < 1 || interval < 0 || double.IsNaN(interval) || double.IsInfinity(interval)) throw new ArgumentException("目标数或间隔无效");
            int previous = -1;
            foreach (var record in records)
            {
                if (record.Hit < 0 || record.Hit < previous || record.Damage < 0 || record.Target < 0 || record.Target >= targets)
                    throw new ArgumentException("记录必须按命中排序，且目标与伤害有效。", nameof(records));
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
                if (!_damageSummary.TryRecord(record.Id, record.Damage))
                {
                    Duplicates++;
                    continue;
                }
                int row = record.Target / _columns;
                int col = record.Target % _columns;
                var position = new Vector3((col - (_columns - 1) * 0.5f) * Mathf.Min(145, 780f / _columns),
                    ((_rows - 1) * 0.5f - row) * Mathf.Min(85, 360f / _rows) - 50);
                int ordinal = _damageSummary.Consumed;
                bool emphasized = _emphasis switch
                {
                    EmphasisMode.All => true,
                    EmphasisMode.FixedGap => _gap > 0 && ordinal % (_gap + 1) == 0,
                    EmphasisMode.Probability => _rolls[ordinal - 1],
                    _ => false
                };
                int before = Active;
                _damageText.Show(record.Damage, position, emphasized ? _styles.Emphasis : _styles.Normal);
                Generated += Active - before;
                Peak = Math.Max(Peak, Active);
            }
            if (_next == _records.Count) _damageSummary.EndAttack();
            AdvanceTo(end, speed);
        }

        private void AdvanceTo(double time, double speed)
        {
            int before = Active;
            _damageSummary.Tick((float)((time - _time) / speed));
            _damageText.Tick((float)(time - _time));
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
            _damageText.Clear();
            _damageSummary.BeginAttack();
            _time = 0;
            _next = Generated = Retired = Peak = Duplicates = 0;
        }
    }
}
