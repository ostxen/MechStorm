using System;
using System.Collections.Generic;
using MechStorm.Presentation.Units;
using UnityEngine;

namespace MechStorm.DamageText.Editor
{
    /// <summary>一次播放对应一次模拟行动，记录编号只在该行动内唯一。</summary>
    public sealed class DamageTextPlayback
    {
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

        private readonly BattleDamageTextPresenter _presenter;
        private readonly DamageTextStyles _styles;
        private readonly BattleComboPresenter _summary;
        private IReadOnlyList<Record> _records = Array.Empty<Record>();
        private int _next, _columns, _rows;
        private double _time, _interval;
        private int _emphasisEvery;

        public int Generated { get; private set; }
        public int Active => _presenter.Count;
        public int Retired { get; private set; }
        public int Peak { get; private set; }
        public int Duplicates { get; private set; }
        public int Lost => _summary.Consumed - Generated;
        public int Combo => _summary.Count;
        public long Total => _summary.Total;
        public bool ShowingSummary => _summary.Visible;
        public bool Running => _next < _records.Count || Active != 0;

        public DamageTextPlayback(BattleDamageTextPresenter presenter, DamageTextStyles styles, BattleComboPresenter summary)
        {
            _presenter = presenter;
            _styles = styles;
            _summary = summary;
        }

        /// <summary>记录按命中先后排列，允许目标提前退出或同一时点有多条记录。</summary>
        public void Start(IReadOnlyList<Record> records, int targets, double interval, int emphasisEvery)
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
            _emphasisEvery = emphasisEvery;
            Advance(0);
        }

        public void Advance(double seconds, int speed = 1)
        {
            if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (speed < 1) throw new ArgumentOutOfRangeException(nameof(speed));
            double end = _time + seconds * speed;
            // 跨帧先推进已存在的数字到命中时点，不能让新数字消耗整帧的时间。
            while (_next < _records.Count && _records[_next].Hit * _interval <= end)
            {
                var record = _records[_next++];
                double at = record.Hit * _interval;
                if (at > _time) AdvanceTo(at, speed);
                if (!_summary.TryRecord(record.Id, record.Damage))
                {
                    Duplicates++;
                    continue;
                }
                int row = record.Target / _columns;
                int col = record.Target % _columns;
                var position = new Vector3((col - (_columns - 1) * 0.5f) * Mathf.Min(145, 780f / _columns),
                    ((_rows - 1) * 0.5f - row) * Mathf.Min(85, 360f / _rows) - 50);
                bool red = _emphasisEvery > 0 && _summary.Consumed % _emphasisEvery == 0;
                int before = Active;
                _presenter.Show(record.Damage, position, red ? _styles.Emphasis : _styles.Normal);
                Generated += Active - before;
                Peak = Math.Max(Peak, Active);
            }
            if (_next == _records.Count) _summary.EndAttack();
            AdvanceTo(end, speed);
        }

        private void AdvanceTo(double time, int speed)
        {
            int before = Active;
            _summary.Tick((float)((time - _time) / speed));
            _presenter.Tick((float)(time - _time));
            Retired += before - Active;
            _time = time;
        }

        public void Clear()
        {
            _presenter.Clear();
            _summary.BeginAttack();
            _records = Array.Empty<Record>();
            _time = 0;
            _next = Generated = Retired = Peak = Duplicates = 0;
        }
    }
}
