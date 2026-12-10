
using System;
using UnityEngine;
using UnityEngine.UIElements;
using ActionSequenceEditor.Presentation.Timeline;

namespace ActionSequenceEditor.Views.UIToolkit
{
    /// <summary>时间轴表面周边拥有滚动条和视域范围，同步期间不回送控件事件。</summary>
    internal sealed class TimelineViewport
    {
        /// <summary>绘制时间轴主体内容。</summary>
        public VisualElement Body { get; } = new VisualElement();
        /// <summary>时间轴底部的控件区域。</summary>
        public VisualElement Footer { get; } = new VisualElement { name = "timeline-footer" };
        /// <summary>输入所关联的时间轴画布。</summary>
        private readonly TimelineCanvas canvas;
        /// <summary>本窗口独立维护的视口状态。</summary>
        private readonly TimelineWorkspace workspace;
        /// <summary>界面的滚动位置。</summary>
        private readonly Scroller scroll;
        /// <summary>用于调整可见时间区间的控件。</summary>
        private readonly MinMaxSlider range;
        /// <summary>无内容时占据剩余空间的元素。</summary>
        private readonly VisualElement blank;
        /// <summary>是否正在把视口状态写回控件。</summary>
        private bool syncing;
        /// <summary>用输入所关联的时间轴画布和本窗口独立维护的视口状态初始化 TimelineViewport。</summary>
        public TimelineViewport(TimelineCanvas canvas, TimelineWorkspace workspace, Action sync)
        {
            this.canvas = canvas; this.workspace = workspace;
            Body.style.flexGrow = 1; Body.style.minHeight = 0; Body.style.flexDirection = FlexDirection.Row;
            Body.Add(canvas);
            scroll = new Scroller(0, 0, value => { if (!syncing) canvas.Presenter.Scroll(value); }, SliderDirection.Vertical);
            scroll.style.width = 14; scroll.style.flexShrink = 0; Body.Add(scroll);
            Footer.style.height = ActionSequenceEditorWindow.BottomHeight; Footer.style.flexShrink = 0; Footer.style.flexDirection = FlexDirection.Row;
            blank = new VisualElement { name = "timeline-footer-blank" }; blank.style.width = workspace.LeftWidth + 9; blank.style.flexShrink = 0; Footer.Add(blank);
            range = new MinMaxSlider(0, 7, 0, 7) { name = "timeline-view-range" }; range.style.flexGrow = 1;
            range.RegisterValueChangedCallback(e => { if (!syncing && canvas.State.HasSequence) canvas.Presenter.ViewRange(e.newValue.x, e.newValue.y); });
            range.style.marginLeft = 0; range.style.marginRight = 5; range.style.marginTop = 0; range.style.height = 18;
            range.RegisterCallback<PointerDownEvent>(e => { if (e.clickCount == 2 && canvas.State.HasSequence) { canvas.Presenter.Fit(); sync(); } });
            Footer.Add(range);
        }
        /// <summary>将控件同步到当前状态。</summary>
        public void Sync()
        {
            Footer.style.display = canvas.State.HasSequence ? DisplayStyle.Flex : DisplayStyle.None;
            blank.style.width = workspace.LeftWidth + 9;
            canvas.SyncRuler();
            syncing = true;
            try
            {
                var height = canvas.State.Rows.Count * ActionSequenceEditorWindow.RowHeight + 32;
                scroll.highValue = Mathf.Max(0, height - canvas.contentRect.height);
                scroll.style.display = canvas.State.HasSequence && scroll.highValue > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                scroll.Adjust(canvas.contentRect.height / Mathf.Max(1, height));
                workspace.ScrollY = Mathf.Clamp(workspace.ScrollY, 0, scroll.highValue); scroll.value = workspace.ScrollY;
                canvas.SyncAddGroup();
                if (canvas.State.HasSequence)
                {
                    range.highLimit = Mathf.Max(.001f, canvas.State.Duration);
                    range.SetValueWithoutNotify(new Vector2(workspace.ViewTimeMin, workspace.ViewTimeMax));
                }
            }
            finally { syncing = false; }
            canvas.MarkDirtyRepaint();
        }
    }
}
