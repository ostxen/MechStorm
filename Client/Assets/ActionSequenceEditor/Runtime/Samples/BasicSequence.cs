using System;

namespace ActionSequenceEditor.Model
{
    /// <summary>基础样例从空白文档开始，可添加事件轨道和点标记。</summary>
    [Serializable, Name("基础样例（空白）")]
    public sealed class BasicSequence : ActionSequence { }

    /// <summary>可直接添加到空白序列的点事件轨。</summary>
    [Serializable, Name("事件轨道"), Attachable(typeof(BasicSequence))]
    public sealed class EventTrack : ActionTrack { }

    /// <summary>记录一个时间点，不派发游戏事件。</summary>
    [Serializable, Name("点标记"), Attachable(typeof(EventTrack))]
    public sealed class EventMarker : PointClip
    {
        /// <summary>节点配置是否有效。</summary>
        public override bool IsValid => true;
    }
}
