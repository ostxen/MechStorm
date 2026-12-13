using System;
using ActionSequenceEditor;
using ActionSequenceEditor.Model;

namespace MechStorm.Presentation.Actions
{
    /// <summary>机兵表现时间轴，命中时刻由作者对照姿势标定。</summary>
    [Serializable, Name("机兵动作序列"), Description("双剑普通攻击。打开机兵预览，逐帧定位后添加命中。")]
    public sealed class MechActionSequence : ActionSequenceEditor.Model.ActionSequence
    {
        /// <summary>预置一次普通攻击，不猜测接触帧。</summary>
        public MechActionSequence()
        {
            var track = new MechAnimationTrack { Name = "机兵动画" };
            track.Clips.Add(new MechAnimationClip());
            AddRootContainer(track);
            AddRootContainer(new MechEventTrack { Name = "动作事件" });
            Init();
            RangeMax = Length;
        }
    }

    /// <summary>机兵主体动画轨。</summary>
    [Serializable, Unique, Name("机兵动画"), Attachable(typeof(MechActionSequence))]
    public sealed class MechAnimationTrack : ActionTrack { }

    /// <summary>使用正式动画库的业务键，不保存 Unity 资源路径。</summary>
    [Serializable, Name("动画片段"), Attachable(typeof(MechAnimationTrack))]
    public sealed class MechAnimationClip : ActionClip
    {
        /// <summary>双剑普通攻击在动画库中的键。</summary>
        public const string Attack = "DualSword.Attack01";

        /// <summary>持久化动画库中的业务键，资源查找留给预览端。</summary>
        [MenuName("动画")] public string AnimationKey = Attack;

        /// <summary>编辑器通过可写的 Length 重写识别可伸缩片段，沿用原序列的长度字段。</summary>
        public override float Length { get => base.Length; set => base.Length = value; }

        /// <summary>时间轴直接展示实际保存的键。</summary>
        public override string Info => AnimationKey;

        /// <summary>运行时数据不依赖编辑器资源目录。</summary>
        public override bool IsValid => !string.IsNullOrWhiteSpace(AnimationKey);
    }

    /// <summary>只记录表现时刻的点事件轨。</summary>
    [Serializable, Name("动作事件"), Attachable(typeof(MechActionSequence))]
    public sealed class MechEventTrack : ActionTrack { }

    /// <summary>零时长的命中提示，不做命中判定或结算。</summary>
    [Serializable, Name("命中 (Hit)"), Attachable(typeof(MechEventTrack)), Color(1f, 0.55f, 0.16f)]
    public sealed class HitMarker : PointClip
    {
        /// <summary>无需额外事件参数。</summary>
        public override bool IsValid => true;
    }
}
