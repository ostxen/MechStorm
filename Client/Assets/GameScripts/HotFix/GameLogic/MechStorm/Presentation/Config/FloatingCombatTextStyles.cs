using System;
using System.Collections.Generic;
using UnityEngine;

namespace MechStorm.Presentation.Config
{
    /// <summary>局部战斗飘字共享运动参数，右侧伤害汇总保留独立色值。</summary>
    [CreateAssetMenu(menuName = "MechStorm/Battle/Floating Combat Text Styles")]
    public sealed class FloatingCombatTextStyles : ScriptableObject
    {
        /// <summary>沿用正式资产文件名对应的 YooAsset 地址。</summary>
        public const string Address = nameof(FloatingCombatTextStyles);
        [Min(1)] public float FontSize = 32;
        [InspectorName("普通伤害")] public FloatingCombatTextStyle Normal = new();
        [InspectorName("强调伤害")] public FloatingCombatTextStyle Emphasis = new() { Tint = new Color32(255, 69, 65, 255), Size = 1.3f };
        [InspectorName("治疗")] public FloatingCombatTextStyle Healing = new() { Tint = new Color32(104, 237, 148, 255), ShowPlus = true };
        [InspectorName("未命中")] public FloatingCombatTextStyle Miss = new() { Tint = new Color32(211, 221, 239, 255) };
        [InspectorName("闪避")] public FloatingCombatTextStyle Dodge = new() { Tint = new Color32(116, 216, 255, 255) };
        [InspectorName("免疫")] public FloatingCombatTextStyle Immune = new() { Tint = new Color32(146, 232, 219, 255), Rise = 36 };
        [InspectorName("无效")] public FloatingCombatTextStyle Invalid = new() { Tint = new Color32(182, 189, 205, 255), Rise = 42 };
        [InspectorName("暴击")] public FloatingCombatTextStyle Critical = new() { Tint = new Color32(255, 151, 65, 255), Size = 1.3f };
        [InspectorName("弱点")] public FloatingCombatTextStyle Weakness = new() { Tint = new Color32(255, 217, 92, 255), Size = 1.15f };
        [Header("右侧汇总")]
        [InspectorName("连击次数")] public Color HitsTint = new Color32(255, 205, 94, 255);
        [InspectorName("总伤害")] public Color TotalTint = new Color32(255, 218, 57, 255);
        [InspectorName("中文标签")] public Color CaptionTint = new Color32(255, 242, 208, 255);
        /// <summary>同一组数字和文字共用弹射方向设置。</summary>
        public FloatingCombatTextTrajectory Trajectory = new();
    }

    /// <summary>原有样式默认仍按上浮和横向分散绘制。</summary>
    public enum FloatingCombatTextPath { Original, Vertical, Fan, Radial, Ballistic, Stages }

    /// <summary>所有预设都可由这四种局部位移组成。</summary>
    public enum FloatingCombatTextMotion { Directional, Spread, Hold, Ballistic }

    /// <summary>阶段的方向相对屏幕，位移相对上一段的实际终点。</summary>
    [Serializable]
    public sealed class FloatingCombatTextMotionStage
    {
        public string Name = "上浮";
        public FloatingCombatTextMotion Motion;
        [Min(0.01f)] public float Seconds = 0.25f;
        [Range(-180, 180)] public float Direction;
        [Range(0, 360)] public float Angle = 120;
        [Min(0)] public float MinDistance = 75, MaxDistance = 75;
        [Min(0)] public float Gravity = 520;
        public AnimationCurve Travel = AnimationCurve.Linear(0, 0, 1, 1);
        [NonSerialized] internal float Start, End, Origin, Finish;

        /// <summary>扣除曲线起值，避免编辑关键帧后在接缝处跳变。</summary>
        internal Vector2 Offset(float lane, float distanceFactor, float age)
        {
            if (Motion == FloatingCombatTextMotion.Hold || age <= 0) return Vector2.zero;
            bool finished = age >= End;
            float seconds = finished ? Seconds : age - Start;
            float travel = finished ? Finish : Travel.Evaluate(seconds / Seconds) - Origin;
            float span = Motion == FloatingCombatTextMotion.Directional ? 0 : Angle;
            float radians = (Direction + lane * span * 0.5f) * Mathf.Deg2Rad;
            var delta = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians)) * (Mathf.Lerp(MinDistance, MaxDistance, distanceFactor) * travel);
            if (Motion == FloatingCombatTextMotion.Ballistic) delta.y -= 0.5f * Gravity * seconds * seconds;
            return delta;
        }
    }

    /// <summary>从出生偏移出发，按归一化寿命采样位移。</summary>
    [Serializable]
    public sealed class FloatingCombatTextTrajectory
    {
        /// <summary>切换轨迹不改变已生成数字的年龄。</summary>
        public FloatingCombatTextPath Path;
        /// <summary>普通和强调共享阶段和总时长，不为每个数字构造时间线。</summary>
        public List<FloatingCombatTextMotionStage> Stages = new();
        public float Duration { get; private set; }

        /// <summary>反序列化及编辑后重新计算共享的时间边界和曲线端点。</summary>
        public void Rebuild()
        {
            Duration = 0;
            foreach (var stage in Stages)
            {
                stage.Seconds = Mathf.Max(0.01f, stage.Seconds);
                stage.Start = Duration;
                Duration += stage.Seconds;
                stage.End = Duration;
                stage.Origin = stage.Travel.Evaluate(0);
                stage.Finish = stage.Travel.Evaluate(1) - stage.Origin;
            }
        }

        /// <summary>每条记录从自己的年龄求位置，跨帧、暂停和倒拖不依赖上一帧坐标。</summary>
        private Vector2 SampleStages(float lane, float elapsed)
        {
            var offset = Vector2.zero;
            float factor = Mathf.Repeat(lane * 7.31f + 0.5f, 1);
            foreach (var stage in Stages)
            {
                if (elapsed <= stage.Start) break;
                offset += stage.Offset(lane, factor, elapsed);
                if (elapsed < stage.End) break;
            }
            return offset;
        }
        /// <summary>正上方为零度，顺时针为正。</summary>
        [Range(-180, 180)] public float Direction;
        /// <summary>扇形和抛物线的完整张角。</summary>
        [Range(0, 360)] public float Angle = 120;
        /// <summary>不含重力的最短射程。</summary>
        [Min(0)] public float MinDistance = 70;
        /// <summary>不含重力的最长射程。</summary>
        [Min(0)] public float MaxDistance = 115;
        /// <summary>画布单位每秒平方。</summary>
        [Min(0)] public float Gravity = 520;
        /// <summary>曲线斜率控制移动速度，不影响弹道重力的时间。</summary>
        public AnimationCurve Travel = AnimationCurve.Linear(0, 0, 1, 1);

        /// <summary>沿用每条数字的固定分散值，暂停编辑时不重新抽取方向。</summary>
        public Vector2 Sample(float lane, float normalizedTime, float elapsed)
        {
            if (Path == FloatingCombatTextPath.Stages) return SampleStages(lane, elapsed);
            float distance = Mathf.Lerp(MinDistance, MaxDistance, Mathf.Repeat(lane * 7.31f + 0.5f, 1));
            float travel = distance * Travel.Evaluate(normalizedTime);
            if (Path == FloatingCombatTextPath.Vertical) return Vector2.up * travel;
            float span = Path == FloatingCombatTextPath.Radial ? 360 : Angle;
            float radians = (Direction + lane * span * 0.5f) * Mathf.Deg2Rad;
            var offset = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians)) * travel;
            if (Path == FloatingCombatTextPath.Ballistic) offset.y -= 0.5f * Gravity * elapsed * elapsed;
            return offset;
        }
    }

    /// <summary>曲线横轴为归一化寿命，距离使用画布单位。</summary>
    [Serializable]
    public sealed class FloatingCombatTextStyle
    {
        [InspectorName("颜色")] public Color Tint = Color.white;
        [Min(0.01f)] public float Size = 1;
        public float CharacterSpacing;
        [InspectorName("正数显示加号")] public bool ShowPlus;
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
