using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ActionSequenceEditor.Presentation.Timeline
{
    /// <summary>渲染状态只含值和本窗口不透明键，不把可写领域集合交给视图。</summary>
    public sealed class TimelineRenderState
    {
        /// <summary>时间轴的可见行。</summary>
        public IReadOnlyList<TimelineRowState> Rows { get; }
        /// <summary>当前轨道或快照中的片段。</summary>
        public IReadOnlyList<TimelineClipState> Clips { get; }
        /// <summary>布局使用的视口尺寸。</summary>
        public TimelineSize Size { get; }
        /// <summary>左侧标题栏宽度（像素）。</summary>
        public float LeftWidth { get; }
        /// <summary>时间内容区域的起始横坐标。</summary>
        public float ContentLeft => LeftWidth + Size.ContentInset;
        /// <summary>允许的最小值。</summary>
        public float Minimum { get; }
        /// <summary>允许的最大值。</summary>
        public float Maximum { get; }
        /// <summary>视口垂直滚动偏移（像素）。</summary>
        public float ScrollY { get; }
        /// <summary>在时间轴上读取或定位播放头。</summary>
        public float Playhead { get; }
        /// <summary>框选区域的矩形。</summary>
        public TimelineRect? Marquee { get; }
        /// <summary>轨道或分组的插入指示。</summary>
        public InsertionIndicator Insertion { get; }
        /// <summary>显示本次拖动涉及的起止参考线。</summary>
        public IReadOnlyList<ClipGuideState> Guides { get; }
        /// <summary>指针是否应显示缩放形状。</summary>
        public bool ResizeCursor { get; }
        /// <summary>对应的时间跨度（秒）。</summary>
        public float Duration { get; }
        /// <summary>范围播放的开始时间。</summary>
        public float RangeStart { get; }
        /// <summary>范围播放的结束时间。</summary>
        public float RangeEnd { get; }
        /// <summary>序列是否正在播放。</summary>
        public bool Playing { get; }
        /// <summary>是否启用范围播放。</summary>
        public bool RangeEnabled { get; }
        /// <summary>当前是否已载入序列。</summary>
        public bool HasSequence { get; }
        /// <summary>用布局所包含的行和片段集合或其编辑入口初始化 TimelineRenderState。</summary>
        public TimelineRenderState(IEnumerable<TimelineRowState> rows, IEnumerable<TimelineClipState> clips,
            TimelineSize size, TimelineWorkspace workspace, float playhead, TimelineRect? marquee, InsertionIndicator insertion = default,
            IEnumerable<ClipGuideState> guides = null, bool resizeCursor = false, ActionSequenceEditor.Model.ActionSequence sequence = null,
            bool playing = false, bool rangeEnabled = false)
        {
            Rows = Array.AsReadOnly(rows.ToArray()); Clips = Array.AsReadOnly(clips.ToArray()); Size = size;
            LeftWidth = workspace.LeftWidth; Minimum = workspace.ViewTimeMin; Maximum = workspace.ViewTimeMax;
            ScrollY = workspace.ScrollY; Playhead = playhead; Marquee = marquee; Insertion = insertion;
            Guides = Array.AsReadOnly((guides ?? Enumerable.Empty<ClipGuideState>()).ToArray()); ResizeCursor = resizeCursor;
            HasSequence = sequence != null; Duration = sequence?.Length ?? 0; RangeStart = sequence?.RangeMin ?? 0; RangeEnd = sequence?.RangeMax ?? 0;
            Playing = playing; RangeEnabled = rangeEnabled;
        }
    }
    /// <summary>保存单行绘制值，键只在本窗口当前布局中解析。</summary>
    public readonly struct TimelineRowState
    {
        /// <summary>行标识及其在层级中的深度。</summary>
        public readonly int Key, Depth;
        /// <summary>显示标题和节点类型名。</summary>
        public readonly string Title, TypeName;
        /// <summary>控制层级展开、锁定、启用及选择外观的行状态。</summary>
        public readonly bool IsGroup, CanFold, Collapsed, Locked, Active, Selected;
        /// <summary>目标的布局边界。</summary>
        public readonly TimelineRect Bounds;
        /// <summary>用于绘制节点的颜色。</summary>
        public readonly Color Color;
        /// <summary>用用于标识当前条目或存储位置的键和供界面显示的标题初始化 TimelineRowState。</summary>
        public TimelineRowState(int key, int depth, string title, string typeName, bool group, bool canFold,
            bool collapsed, bool locked, bool active, bool selected, TimelineRect bounds, Color color = default)
        { Key = key; Depth = depth; Title = title; TypeName = typeName; IsGroup = group; CanFold = canFold;
            Collapsed = collapsed; Locked = locked; Active = active; Selected = selected; Bounds = bounds; Color = color; }
    }
    /// <summary>保存片段几何与显示能力，不向视图暴露可写片段。</summary>
    public readonly struct TimelineClipState
    {
        /// <summary>片段标识及所在行的标识。</summary>
        public readonly int Key, RowKey;
        /// <summary>显示标题和节点类型名。</summary>
        public readonly string Title, TypeName;
        /// <summary>决定片段绘制和交互方式的状态。</summary>
        public readonly bool Point, Selected, Locked, CanResize;
        /// <summary>目标的布局边界。</summary>
        public readonly TimelineRect Bounds;
        /// <summary>用于绘制节点的颜色。</summary>
        public readonly Color Color;
        /// <summary>淡入和淡出边界的横坐标。</summary>
        public readonly float BlendInX, BlendOutX;
        /// <summary>时序校验、淡出显示及前方重叠状态。</summary>
        public readonly bool Valid, DrawBlendOut, OverlapBefore;
        /// <summary>用用于标识当前条目或存储位置的键和供界面显示的标题初始化 TimelineClipState。</summary>
        public TimelineClipState(int key, int rowKey, string title, string typeName, bool point, bool selected, bool locked, bool canResize, TimelineRect bounds,
            Color color = default, float blendInX = 0, float blendOutX = 0, bool valid = true, bool drawBlendOut = true, bool overlapBefore = false)
        { Key = key; RowKey = rowKey; Title = title; TypeName = typeName; Point = point; Selected = selected; Locked = locked; CanResize = canResize; Bounds = bounds;
            Color = color; BlendInX = blendInX; BlendOutX = blendOutX; Valid = valid; DrawBlendOut = drawBlendOut; OverlapBefore = overlapBefore; }
    }
    /// <summary>时间参考线随手势快照生成，视图不再自行寻找磁吸对象。</summary>
    public readonly struct ClipGuideState
    {
        /// <summary>时间轴位置（秒）。</summary>
        public readonly float Time;
        /// <summary>参考线是否为实线以及是否可见。</summary>
        public readonly bool Solid, Visible;
        /// <summary>用计算或读取时间的位置和当前筛选后可见的候选项初始化 ClipGuideState。</summary>
        public ClipGuideState(float time, bool solid, bool visible = true) { Time = time; Solid = solid; Visible = visible; }
    }
}
