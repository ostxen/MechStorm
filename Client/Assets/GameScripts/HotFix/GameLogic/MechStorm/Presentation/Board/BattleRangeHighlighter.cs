using MechStorm.Presentation.Config;
using System;
using System.Collections.Generic;
using UnityEngine;
using GridPoint = MechStorm.Battle.Foundation.Vector2Int;

namespace MechStorm.Presentation.Board
{
    /// <summary>在棋盘上区分移动范围、攻击范围和技能目标。</summary>
    public sealed class BattleRangeHighlighter : IDisposable
    {
        /// <summary>本场战斗的地格样式。</summary>
        private readonly BattleGridOverlayStyle _style;
        /// <summary>棋盘横向格数。</summary>
        private readonly int _width;
        /// <summary>棋盘纵向格数。</summary>
        private readonly int _height;
        /// <summary>当前棋盘的范围绘制器。</summary>
        private readonly GridOverlayRenderer _overlay;
        /// <summary>绘制移动边界的完整可达格集合。</summary>
        private readonly HashSet<Vector2Int> _move = new();

        /// <summary>将范围标记对齐到指定棋盘，使用该场景的战斗样式。</summary>
        public BattleRangeHighlighter(int width, int height, GridCoordinateConverter grid, Material material,
            BattleGridOverlayStyle style, UnityEngine.SceneManagement.Scene scene = default)
        {
            _style = style ? style : throw new ArgumentNullException(nameof(style));
            _width = width;
            _height = height;
            _overlay = new GridOverlayRenderer("BattleRangeHighlights", grid.Origin + Vector3.up * .012f, grid.CellSize, material, scene);
        }

        /// <summary>刷新本次行动的地格标记，并保留完整的可移动边界。</summary>
        public void Show(IReadOnlyDictionary<GridPoint, BattleCellHighlightType> highlights,
            IReadOnlyList<GridPoint> movePositions = null, bool selectingCommand = false)
        {
            if (_style.GeometryError is string error) throw new InvalidOperationException(error);
            var attackShape = _style.Shape(false);
            var abilityShape = _style.Shape(true);
            _overlay.Begin();
            foreach (var entry in highlights)
            {
                var p = entry.Key;
                if (p.X < 0 || p.X >= _width || p.Y < 0 || p.Y >= _height)
                    throw new ArgumentOutOfRangeException(nameof(highlights));
                if (entry.Value == BattleCellHighlightType.Move) continue;
                var colors = _style.Colors(entry.Value, selectingCommand);
                _overlay.DrawCell(new Vector2Int(p.X, p.Y), IsAbilityTile(entry.Value) ? abilityShape : attackShape, colors.Fill, colors.Ink);
            }
            // 轮廓来自完整可移动集合，不因格子被攻击/目标色覆盖而断开。
            _move.Clear();
            if (movePositions != null)
            {
                for (int i = 0; i < movePositions.Count; i++)
                {
                    var p = movePositions[i];
                    _move.Add(new Vector2Int(p.X, p.Y));
                }
                _overlay.DrawRegionOutline(_move, _style.MoveColor, _style.MoveWidth, _style.MoveRadius);
            }
            _overlay.Apply();
        }

        /// <summary>识别需要技能格外短线的范围和目标标记。</summary>
        private static bool IsAbilityTile(BattleCellHighlightType type) => type is
            BattleCellHighlightType.Ability or BattleCellHighlightType.ValidAbilityTarget or BattleCellHighlightType.SelectedAbilityTarget;

        /// <summary>撤下当前范围，保留覆盖层以供后续选择使用。</summary>
        public void Clear() => _overlay.Clear();
        /// <summary>结束范围显示并释放对应的绘制资源。</summary>
        public void Dispose() => _overlay.Dispose();
    }
}
