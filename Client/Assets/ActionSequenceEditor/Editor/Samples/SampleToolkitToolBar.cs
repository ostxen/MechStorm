
namespace ActionSequenceEditor.Samples
{
    /// <summary>为 UI Toolkit 工具栏提供样例预览入口。</summary>
    [ToolKitBarFor(typeof(SampleSequence))]
    public sealed class SampleToolkitUIToolBar : UIToolKitBar
    {
        /// <summary>构建窗口的 UI Toolkit 控件树。</summary>
        public override UnityEngine.UIElements.VisualElement CreateGUI(SequenceViewContext context) =>
            new UnityEditor.UIElements.ToolbarButton(() => SamplePreviewWindow.ShowFor(context)) { text = EditorText.PreviewTitle };
    }
}
