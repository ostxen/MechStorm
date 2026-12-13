using System;
using TMPro;
using UnityEngine;

namespace MechStorm.Presentation.Units
{
    /// <summary>同一批次共用字体和材质，样式只改变字形布局和顶点属性。</summary>
    [CreateAssetMenu(menuName = "MechStorm/Battle/Damage Text Styles")]
    public sealed class DamageTextStyles : ScriptableObject
    {
        public TMP_FontAsset Font;
        [Min(1)] public float FontSize = 32;
        public DamageTextStyle Normal = new();
        public DamageTextStyle Emphasis = new() { Tint = Color.red, Size = 1.3f };
    }

    /// <summary>曲线横轴为归一化寿命，距离使用画布单位。</summary>
    [Serializable]
    public sealed class DamageTextStyle
    {
        public Color Tint = Color.white;
        [Min(0.01f)] public float Size = 1;
        public float CharacterSpacing;
        [Min(0.01f)] public float Duration = 0.7f;
        public Vector2 SpawnOffset = new(0, 24);
        [Min(0)] public float HorizontalSpread = 24;
        public float Rise = 60;
        public AnimationCurve Travel = AnimationCurve.Linear(0, 0, 1, 1);
        public AnimationCurve Scale = new(new Keyframe(0, 0.7f), new Keyframe(0.1f, 1.25f),
            new Keyframe(0.2f, 1), new Keyframe(1, 1));
        public AnimationCurve Opacity = new(new Keyframe(0, 1), new Keyframe(0.64f, 1), new Keyframe(1, 0));
    }
}
