using UnityEngine.UIElements;

namespace ActionSequenceEditor
{
    /// <summary>定义按序列类型提供的 UI Toolkit 工具栏。</summary>
    public abstract class UIToolKitBar
    {
        /// <summary>构建窗口的 UI Toolkit 控件树。</summary>
        public abstract VisualElement CreateGUI(SequenceViewContext context); 
    }
}
