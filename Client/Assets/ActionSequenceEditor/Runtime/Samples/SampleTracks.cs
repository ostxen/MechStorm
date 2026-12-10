using System;
using ActionSequenceEditor.Model;

namespace ActionSequenceEditor.Samples
{
    /// <summary>样例的三类轨道都挂在此分组下；每条轨道允许添加哪些片段，则由片段的 Attachable 声明。</summary>
    [Serializable, Name("体验分组"), Attachable(typeof(SampleSequence))]
    public sealed class SampleGroup : ActionGroup { }

    /// <summary>承载区间样例片段的轨道。</summary>
    [Serializable, Name("体验/区间轨道"), Attachable(typeof(SampleGroup)), ActionSequenceEditor.Color(0.3f, 0.65f, 1)]
    public sealed class SampleIntervalTrack : ActionTrack
    {
        /// <summary>保存在样例中的备注。</summary>
        [MenuName("轨道备注")] public string Notes = "右键空白新增区间；选中片段后查看 Inspector";
    }

    /// <summary>承载样例时间标记的轨道。</summary>
    [Serializable, Name("体验/点事件轨道"), Attachable(typeof(SampleGroup)), ActionSequenceEditor.Color(1, 0.7f, 0.25f)]
    public sealed class SampleMarkerTrack : ActionTrack { }

    /// <summary>承载循环样例的轨道。</summary>
    [Serializable, Name("体验/内循环轨道"), Attachable(typeof(SampleGroup)), ActionSequenceEditor.Color(0.45f, 0.85f, 0.5f)]
    public sealed class SampleLoopTrack : ActionTrack { }
}
