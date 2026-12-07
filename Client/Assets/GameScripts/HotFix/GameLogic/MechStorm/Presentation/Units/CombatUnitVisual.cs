using System;
using MechStorm.Presentation.Board;
using UnityEngine;
using Vector2Int = MechStorm.Battle.Foundation.Vector2Int;

namespace MechStorm.Presentation.Units
{
    public sealed class CombatUnitVisual
    {
        private readonly Transform _unitTrans;
        private readonly GridCoordinateConverter _coordConverter;
        private readonly float _visualHeightOffset;
        /// <summary>正式战斗接管移入目标格的表现；无动画的视图仍直接定位。</summary>
        public event Action<Vector3, bool> PositionRequested;

        /// <summary>移动或回退到格心。</summary>
        public void MoveTo(Vector2Int position, bool animate)
        {
            if (PositionRequested == null) RefreshPosition(position);
            else PositionRequested(_coordConverter.GridToWorld(position) + Vector3.up * _visualHeightOffset, animate);
        }

        public CombatUnitVisual(Transform unitTrans, GridCoordinateConverter coordConverter, float visualHeightOffset = 0.5f)
        {
            _unitTrans = unitTrans ? unitTrans : throw new ArgumentNullException(nameof(unitTrans));
            _coordConverter = coordConverter ?? throw new ArgumentNullException(nameof(coordConverter));
            _visualHeightOffset = visualHeightOffset;
        }

        public void RefreshPosition(Vector2Int gridPosition)
        {
            _unitTrans.position = _coordConverter.GridToWorld(gridPosition) + Vector3.up * _visualHeightOffset;
        }
    }
}
