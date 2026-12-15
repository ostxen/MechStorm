using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace MechStorm.Presentation.Units
{
    /// <summary>以命中时的世界位置为基准，不持有可能已被移除的目标。</summary>
    public sealed class DamageTextPresenter : IDisposable
    {
        private struct Entry
        {
            public string Digits;
            public Vector3 Position;
            public float Duration;
            public float Elapsed;
            public DamageTextStyle Style;
            public float Lane;
            public bool Visible;
        }

        private readonly Camera _camera;
        private readonly DamageTextRenderer _renderer;
        /// <summary>仅使用样式集构造时可覆盖单条样式的上浮轨迹。</summary>
        private readonly DamageTextStyles _styles;
        private readonly List<Entry> _entries = new();
        private bool _layoutDirty;
        private float _nextLane;

        public int Count => _entries.Count;

        private readonly float _fontSize;

        /// <summary>正式战斗使用单条样式，预览可叠加可编辑轨迹。</summary>
        public DamageTextPresenter(Camera camera, DamageDigitAtlas digits, float width, float fontSize, DamageTextStyles styles = null)
        {
            if (fontSize <= 0) throw new ArgumentOutOfRangeException(nameof(fontSize));
            _camera = camera;
            _styles = styles;
            _fontSize = fontSize;
            styles?.Trajectory.Rebuild();
            _renderer = new DamageTextRenderer(camera, width, digits, "BattleDamageText");
        }

        /// <summary>同帧可追加多次，最后一次性 Tick(0) 提交，不消耗新数字的寿命。</summary>
        public void Show(int damage, Vector3 position, float duration) => Add(damage, position, duration, null);

        public void Show(int damage, Vector3 position, DamageTextStyle style)
        {
            float lifetime = _styles?.Trajectory is { Path: DamageTextPath.Stages, Duration: > 0 } path ? path.Duration : style.Duration;
            Add(damage, position, lifetime, style);
        }

        private void Add(int damage, Vector3 position, float duration, DamageTextStyle style)
        {
            if (damage < 0) throw new ArgumentOutOfRangeException(nameof(damage));
            if (!(duration > 0) || float.IsInfinity(duration)) throw new ArgumentOutOfRangeException(nameof(duration));
            _entries.Add(new Entry
            {
                Digits = damage.ToString(CultureInfo.InvariantCulture), Position = position, Duration = duration,
                Style = style, Lane = _nextLane
            });
            // 用黄金分割步长在 [-1,1) 分散，避免固定槽数与每段目标数相同时反复落在同一位置。
            if (style != null) _nextLane = Mathf.Repeat(_nextLane + 2.236068f, 2f) - 1f;
            _layoutDirty = true;
        }

        /// <summary>按传入的表现时间推进；暂停时仍可重新投影。</summary>
        public void Tick(float deltaTime)
        {
            if (!(deltaTime >= 0) || float.IsInfinity(deltaTime)) throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if (_entries.Count == 0) return;
            int live = 0;
            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                entry.Elapsed += deltaTime;
                if (entry.Elapsed >= entry.Duration)
                {
                    _layoutDirty = true;
                    continue;
                }

                var screen = _camera.WorldToScreenPoint(entry.Position);
                bool visible = screen.z >= _camera.nearClipPlane && screen.z <= _camera.farClipPlane;
                _layoutDirty |= entry.Visible != visible;
                entry.Visible = visible;
                _entries[live++] = entry;
                if (!visible) continue;
                var style = entry.Style;
                if (style == null)
                {
                    _renderer.Append(entry.Digits, _renderer.Project(screen), _fontSize, 0, Color.white);
                    continue;
                }
                float t = entry.Elapsed / entry.Duration;
                var offset = style.SpawnOffset;
                if (_styles?.Trajectory is { Path: not DamageTextPath.Original } trajectory)
                {
                    offset += trajectory.Sample(entry.Lane, t, entry.Elapsed);
                }
                else
                {
                    float travel = style.Travel.Evaluate(t);
                    offset.x += entry.Lane * style.HorizontalSpread * (0.5f + 0.5f * travel);
                    offset.y += style.Rise * travel;
                }
                var color = style.Tint;
                color.a *= Mathf.Clamp01(style.Opacity.Evaluate(t));
                float scale = Mathf.Max(0, style.Size * style.Scale.Evaluate(t));
                _renderer.Append(entry.Digits, _renderer.Project(screen) + offset, _fontSize * scale, style.CharacterSpacing * scale, color);
            }
            _entries.RemoveRange(live, _entries.Count - live);
            // 预览段间隔可能长于寿命，保持同一轮下一段的方向序列，重播由 Clear 复位。
            if (live == 0 && _styles == null) _nextLane = 0;
            _renderer.Submit(_layoutDirty);
            _layoutDirty = false;
        }

        public void Clear()
        {
            _entries.Clear();
            _nextLane = 0;
            _renderer.Submit(true);
            _layoutDirty = false;
        }

        public void Dispose()
        {
            _entries.Clear();
            _renderer.Dispose();
        }
    }
}
