using MechStorm.Presentation.CombatGlyph;
using MechStorm.Presentation.Config;
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace MechStorm.Presentation.FloatingCombatText
{
    /// <summary>以命中时的世界位置为基准，不持有可能已被移除的目标。</summary>
    public sealed class FloatingCombatTextSystem : IDisposable
    {
        private struct Entry
        {
            public string Content;
            public CombatGlyphLayout.Run Layout;
            public bool WaitForBattleEnd;
            public Vector3 Position;
            public float Duration;
            public float Elapsed;
            public FloatingCombatTextStyle Style;
            public float Lane;
        }

        private readonly Camera _camera;
        private readonly CombatGlyphRenderer _renderer;
        /// <summary>只在创建时匹配，索引顺序与绘制缓存一致。</summary>
        private readonly GlyphReader _readGlyph;
        private readonly CombatGlyphLayout _layout;
        /// <summary>仅使用样式集构造时可覆盖单条样式的上浮轨迹。</summary>
        private readonly FloatingCombatTextStyles _styles;
        private readonly List<Entry> _entries = new();
        private float _nextLane;

        public int Count => _entries.Count;
        /// <summary>只统计由调用方指定需要等待读完的伤害。</summary>
        public bool HasPendingBattleEndText { get; private set; }

        private readonly float _fontSize;

        /// <summary>正式战斗使用单条样式，预览可叠加可编辑轨迹。</summary>
        public FloatingCombatTextSystem(Camera camera, CombatGlyphCache glyphCache, float width, float fontSize, GlyphReader readGlyph, FloatingCombatTextStyles styles = null)
        {
            if (fontSize <= 0) throw new ArgumentOutOfRangeException(nameof(fontSize));
            _camera = camera;
            _layout = new CombatGlyphLayout(glyphCache);
            _readGlyph = readGlyph;
            _styles = styles;
            _fontSize = fontSize;
            styles?.Trajectory.Rebuild();
            _renderer = new CombatGlyphRenderer(camera, width, glyphCache, "BattleDamageText");
        }

        /// <summary>无动画的定时数字使用相同的投影与回收路径。</summary>
        public void ShowNumber(int value, Vector3 position, float duration) => AddNumber(value, position, duration, null, false);

        /// <summary>正号由样式控制，负号由数值决定。终局只等待调用方明确指定的记录。</summary>
        public void ShowNumber(int value, Vector3 position, FloatingCombatTextStyle style, bool waitForBattleEnd = false)
        {
            AddNumber(value, position, Lifetime(style), style, waitForBattleEnd);
        }

        /// <summary>文字内容由调用方决定，不根据数字猜测战斗结果。</summary>
        public void ShowText(string text, Vector3 position, FloatingCombatTextStyle style)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            Add(text, true, null, position, Lifetime(style), style, false);
        }

        /// <summary>预览分段运动覆盖单条样式的寿命，正式样式仍按自身时长。</summary>
        private float Lifetime(FloatingCombatTextStyle style) =>
            _styles?.Trajectory is { Path: FloatingCombatTextPath.Stages, Duration: > 0 } path ? path.Duration : style.Duration;

        /// <summary>先提升到长整数，保证最小负数也能安全取绝对值。</summary>
        private void AddNumber(int value, Vector3 position, float duration, FloatingCombatTextStyle style, bool waitForBattleEnd)
        {
            string sign = value < 0 ? "-" : value > 0 && style?.ShowPlus == true ? "+" : null;
            string digits = Math.Abs((long)value).ToString(CultureInfo.InvariantCulture);
            Add(digits, false, sign, position, duration, style, waitForBattleEnd);
        }

        /// <summary>保存事件发生时的位置，不在后续帧追踪目标。</summary>
        private void Add(string content, bool isText, string sign, Vector3 position, float duration, FloatingCombatTextStyle style, bool waitForBattleEnd)
        {
            if (!(duration > 0) || float.IsInfinity(duration)) throw new ArgumentOutOfRangeException(nameof(duration));
            var entry = new Entry
            {
                Content = content, WaitForBattleEnd = waitForBattleEnd,
                Layout = isText ? _layout.Add(content, _readGlyph) : _layout.Add(sign, _readGlyph, content),
                Position = position, Duration = duration, Style = style, Lane = _nextLane
            };
            _entries.Add(entry);
            HasPendingBattleEndText |= waitForBattleEnd;
            // 用黄金分割步长在 [-1,1) 分散，避免固定槽数与每段目标数相同时反复落在同一位置。
            if (style != null) _nextLane = Mathf.Repeat(_nextLane + 2.236068f, 2f) - 1f;
        }

        /// <summary>按传入的表现时间推进；暂停时仍可重新投影。</summary>
        public void Tick(float deltaTime)
        {
            if (!(deltaTime >= 0) || float.IsInfinity(deltaTime)) throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if (_entries.Count == 0) return;
            HasPendingBattleEndText = false;
            int live = 0;
            int liveGlyphs = 0;
            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                entry.Elapsed += deltaTime;
                if (entry.Elapsed >= entry.Duration) continue;

                // 离开视野时也保留区间，重新投影时无需重新解析。
                _layout.Retain(ref entry.Layout, ref liveGlyphs);
                HasPendingBattleEndText |= entry.WaitForBattleEnd;
                var screen = _camera.WorldToScreenPoint(entry.Position);
                bool visible = screen.z >= _camera.nearClipPlane && screen.z <= _camera.farClipPlane;
                _entries[live++] = entry;
                if (!visible) continue;
                var style = entry.Style;
                if (style == null)
                {
                    _layout.Append(_renderer, entry.Layout, _renderer.ScreenToRenderPosition(screen), _fontSize, 0, Color.white);
                    continue;
                }
                float t = entry.Elapsed / entry.Duration;
                var offset = style.SpawnOffset;
                if (_styles?.Trajectory is { Path: not FloatingCombatTextPath.Original } trajectory)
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
                var center = _renderer.ScreenToRenderPosition(screen) + offset;
                _layout.Append(_renderer, entry.Layout, center, _fontSize * scale, style.CharacterSpacing * scale, color);
            }
            _entries.RemoveRange(live, _entries.Count - live);
            _layout.Trim(liveGlyphs);
            // 预览段间隔可能长于寿命，保持同一轮下一段的方向序列，重播由 Clear 复位。
            if (live == 0 && _styles == null) _nextLane = 0;
            _renderer.UpdateMesh();
        }

        public void Clear()
        {
            _entries.Clear();
            _layout.Clear();
            _nextLane = 0;
            HasPendingBattleEndText = false;
            _renderer.UpdateMesh();
        }

        public void Dispose()
        {
            _entries.Clear();
            _layout.Clear();
            _renderer.Dispose();
        }
    }
}
