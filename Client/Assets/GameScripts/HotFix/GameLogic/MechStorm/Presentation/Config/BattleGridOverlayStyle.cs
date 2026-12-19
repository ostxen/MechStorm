using System;
using MechStorm.Presentation.Board;
using UnityEngine;

namespace MechStorm.Presentation.Config
{
    /// <summary>统一配置战斗地格标记与移动轮廓的外观。</summary>
    [CreateAssetMenu(menuName = "MechStorm/战斗地格覆盖层样式", fileName = "BattleGridOverlayStyle")]
    public sealed class BattleGridOverlayStyle : ScriptableObject
    {
        /// <summary>定义同一标记的填充色与描边色。</summary>
        [Serializable]
        public struct Palette
        {
            /// <summary>格子填充色，含透明度。</summary>
            [InspectorName("填充（含透明度）")] 
            public Color Fill;
            
            /// <summary>主体描边色。</summary>
            [InspectorName("描边（含透明度）")] 
            public Color Ink;
            public Palette(Color ink, float fillAlpha)
            {
                Ink = ink;
                Fill = new Color(ink.r, ink.g, ink.b, fillAlpha);
            }
        }

        /// <summary>主体宽度，占格宽的百分比。</summary>
        [Header("格子主体 · 格宽百分比")]
        [SerializeField, Range(1, 100), InspectorName("主体宽度 (%)")] 
        private float _width = 89;
        
        /// <summary>主体圆角半径，占格宽的百分比。</summary>
        [SerializeField, Range(.1f, 50), InspectorName("圆角半径 (%)")] 
        private float _radius = 13.5f;
        
        /// <summary>内描边宽度，占格宽的百分比。</summary>
        [SerializeField, Range(.1f, 10), InspectorName("描边宽度 (%)")] 
        private float _stroke = 1.6f;
        
        /// <summary>普通攻击范围配色，含移动重叠格。</summary>
        [Header("攻击与目标")]
        [SerializeField, InspectorName("攻击范围")] 
        private Palette _attack = new(new Color(.96f, .32f, .23f, .47f), .075f);
        
        /// <summary>合法攻击或技能目标的配色。</summary>
        [SerializeField, InspectorName("合法目标")] 
        private Palette _valid = new(new Color(1f, .80f, .15f), .33f);
        
        /// <summary>已选目标的配色。</summary>
        [SerializeField, InspectorName("已选目标")] 
        private Palette _selected = new(new Color(1f, .53f, .08f), .48f);
        
        /// <summary>技能范围及指令选择时的攻击范围配色。</summary>
        [Header("技能范围与外短线")]
        [SerializeField, InspectorName("技能范围")] 
        private Palette _ability = new(new Color(1f, .80f, .16f, .82f), .17f);
        
        /// <summary>技能格外短线颜色。</summary>
        [SerializeField, InspectorName("短线颜色")] 
        private Color _accent = new(1f, .78f, .10f, .78f);
        
        /// <summary>外短线长度，占格宽的百分比。</summary>
        [SerializeField, Range(0, 100), InspectorName("短线长度 (%)")] 
        private float _length = 50;
        
        /// <summary>外短线宽度，占格宽的百分比。</summary>
        [SerializeField, Range(0, 10), InspectorName("短线宽度 (%)")] 
        private float _line = 1.4f;
        
        /// <summary>主体与外短线的净距，占格宽的百分比。</summary>
        [SerializeField, Range(0, 20), InspectorName("主体到短线 (%)")] 
        private float _gap = 2.3f;
        
        /// <summary>移动边界颜色。</summary>
        [Header("移动轮廓")]
        [SerializeField, InspectorName("轮廓颜色")] 
        private Color _moveColor = new(.12f, .68f, 1f, .96f);
        
        /// <summary>移动边界线宽，占格宽的百分比。</summary>
        [SerializeField, Range(.1f, 20), InspectorName("轮廓宽度 (%)")] 
        private float _moveWidth = 2.8f;
        
        /// <summary>移动边界转角半径，占格宽的百分比。</summary>
        [SerializeField, Range(.1f, 50), InspectorName("转角半径 (%)")] 
        private float _moveRadius = 8;

        /// <summary>相邻技能格两条外短线之间的净距，占格宽的百分比。</summary>
        public float NeighborGapPercent => 100 - _width - 2 * (_gap + _line);
        /// <summary>指出会使圆角或短线越界的样式设置，供预览和实战共用。</summary>
        public string GeometryError => _radius > _width / 2 || _stroke > _radius ? "圆角半径不能超过半格主体宽度，描边不能宽于圆角半径。" :
            _moveWidth / 2 > _moveRadius ? "移动轮廓的半线宽不能超过转角半径。" :
            _line > 0 && _length > 0 && NeighborGapPercent < 0 ? "外短线超过格界：请减小主体宽度、短线宽度或间距。" : null;
        public Color MoveColor => _moveColor;
        public float MoveWidth => _moveWidth / 100;
        public float MoveRadius => _moveRadius / 100;

        /// <summary>将 Inspector 中的百分比换算为绘制尺寸，只为技能格启用外短线。</summary>
        internal GridOverlayCellShape Shape(bool ability) => new(_width / 200, _radius / 100, _stroke / 100,
            _gap / 100, _length / 100, ability && _length > 0 ? _line / 100 : 0, _accent);

        /// <summary>为当前选择阶段的范围和目标标记选取配色。</summary>
        internal Palette Colors(BattleCellHighlightType type, bool command) => type switch
        {
            BattleCellHighlightType.Ability => _ability,
            BattleCellHighlightType.Attack when command => _ability,
            BattleCellHighlightType.Attack or BattleCellHighlightType.MoveAndAttack => _attack,
            BattleCellHighlightType.ValidAbilityTarget or BattleCellHighlightType.ValidTarget => _valid,
            BattleCellHighlightType.SelectedAbilityTarget or BattleCellHighlightType.SelectedAttackTarget or BattleCellHighlightType.SelectedActionTarget => _selected,
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
    }
}
