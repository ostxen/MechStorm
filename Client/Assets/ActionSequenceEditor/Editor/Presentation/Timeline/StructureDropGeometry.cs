using System;
using System.Linq;
using ActionSequenceEditor.Model;

namespace ActionSequenceEditor.Presentation.Timeline
{
    /// <summary>候选引用当前真实所有者及移除前边界，几何不修改作者图。</summary>
    public readonly struct StructureDrop
    {
        /// <summary>命中的结构放置位置。</summary>
        public readonly bool Hit;
        /// <summary>拥有当前资源或操作的对象。</summary>
        public readonly ActionGroup Owner;
        /// <summary>在目标容器中插入的位置。</summary>
        public readonly int Boundary;
        /// <summary>视图中的纵坐标（像素）。</summary>
        public readonly float Y;
        /// <summary>用当前绑定或手势所属的对象和在目标容器中插入的位置初始化 StructureDrop。</summary>
        public StructureDrop(ActionGroup owner, int boundary, float y)
        { Hit = true; Owner = owner; Boundary = boundary; Y = y; }
    }

    /// <summary>根区和入组区互斥；组排序始终使用整个可见组块。</summary>
    public static class StructureDropGeometry
    {
        /// <summary>命中的结构放置位置。</summary>
        public static StructureDrop Hit(ActionSequence document, ActionContainer source, TimelineLayout layout,
            TimelineWorkspace workspace, TimelineSize size, float x, float y)
        {
            if (document == null || x < 0 || x >= size.Width || y < 0 || y >= size.Height) return default;
            var contentY = y + workspace.ScrollY;
            var rows = layout.Rows;
            var index = (int)Math.Floor(contentY / size.RowHeight);
            if (index >= rows.Count) return new StructureDrop(null, document.RootContainers.Count, rows.Count * size.RowHeight - workspace.ScrollY);
            var row = rows[index];
            if (source is ActionTrack && x >= 20)
            {
                if (row is ActionGroup group) return new StructureDrop(group, 0, (index + 1) * size.RowHeight - workspace.ScrollY);
                var track = (ActionTrack)row;
                var after = contentY >= (index + .5f) * size.RowHeight;
                var boundary = track.Group == null ? document.RootContainers.ToList().IndexOf(track) : track.Group.Tracks.IndexOf(track);
                return new StructureDrop(track.Group, boundary + (after ? 1 : 0), (index + (after ? 1 : 0)) * size.RowHeight - workspace.ScrollY);
            }
            var root = row is ActionTrack child && child.Group != null ? (ActionContainer)child.Group : (ActionContainer)row;
            var first = index;
            while (first > 0 && !ReferenceEquals(rows[first], root)) first--;
            var end = first + 1;
            if (root is ActionGroup block)
                while (end < rows.Count && rows[end] is ActionTrack member && ReferenceEquals(member.Group, block)) end++;
            var below = source is ActionGroup
                ? contentY >= (first + end) * .5f * size.RowHeight
                : contentY >= (index + .5f) * size.RowHeight;
            return new StructureDrop(null, document.RootContainers.ToList().IndexOf(root) + (below ? 1 : 0),
                (below ? end : first) * size.RowHeight - workspace.ScrollY);
        }
    }
}
