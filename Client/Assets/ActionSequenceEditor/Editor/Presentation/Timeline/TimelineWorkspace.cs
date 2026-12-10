using System;
using System.Collections.Generic;
using System.Linq;
using ActionSequenceEditor.Model;

namespace ActionSequenceEditor.Presentation.Timeline
{
    /// <summary>保存单个窗口的视域、滚动和折叠，不参与作者快照。</summary>
    public sealed class TimelineWorkspace
    {
        /// <summary>当前处理的序列。</summary>
        private ActionSequence sequence;
        /// <summary>已折叠的层级节点。</summary>
        private readonly HashSet<ActionGroup> collapsed = new HashSet<ActionGroup>();
        /// <summary>视口显示的最早时间。</summary>
        private float minimum;
        /// <summary>视口显示的最晚时间。</summary>
        private float maximum = 7;
        /// <summary>垂直滚动量与左侧标题栏宽度。</summary>
        private float scrollY, leftWidth = 240;
        /// <summary>视口垂直滚动偏移（像素）。</summary>
        public float ScrollY { get => scrollY; set { RequireFinite(value); scrollY = Math.Max(0, value); } }
        /// <summary>左侧标题栏宽度（像素）。</summary>
        public float LeftWidth { get => leftWidth; set { RequireFinite(value); leftWidth = Math.Max(0, value); } }
        /// <summary>视口可见时间的起点。</summary>
        public float ViewTimeMin
        {
            get => minimum;
            set { RequireFinite(value); minimum = Math.Min(value, maximum - .25f); }
        }
        /// <summary>视口可见时间的终点。</summary>
        public float ViewTimeMax
        {
            get => maximum;
            set { RequireFinite(value); maximum = Math.Max(value, minimum + .25f); }
        }
        /// <summary>视口涵盖的时间长度。</summary>
        public float ViewTime => maximum - minimum;

        /// <summary>图替换时释放旧引用，不把旧位置上的折叠误套给另一个分组。</summary>
        public void Bind(ActionSequence next)
        {
            if (ReferenceEquals(sequence, next))
            {
                collapsed.RemoveWhere(group => next == null || !next.RootContainers.Contains(group));
                return;
            }
            collapsed.Clear();
            sequence = next;
            if (next == null) ScrollY = 0;
        }

        /// <summary>节点当前是否折叠。</summary>
        public bool IsCollapsed(IDirectable item) => item is ActionGroup group ? collapsed.Contains(group)
            : item?.Parent is ActionGroup parent && collapsed.Contains(parent);

        /// <summary>改变指定节点的折叠状态。</summary>
        public void SetCollapsed(ActionGroup group, bool value)
        {
            if (group == null) throw new ArgumentNullException(nameof(group));
            if (value) collapsed.Add(group); else collapsed.Remove(group);
        }

        /// <summary>先直接设置完整区间，避免两个独立钳制访问器截断平移。</summary>
        public void SetRange(float min, float max)
        {
            RequireFinite(min); RequireFinite(max);
            var span = max - min;
            RequireFinite(span);
            if (span < .25f) throw new ArgumentOutOfRangeException(nameof(max));
            minimum = min; maximum = max;
        }

        /// <summary>拒绝不是有限数的输入。</summary>
        private static void RequireFinite(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value));
        }
    }
}
