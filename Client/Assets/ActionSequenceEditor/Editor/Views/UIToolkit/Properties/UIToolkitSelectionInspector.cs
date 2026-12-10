using UnityEditor;
using UnityEngine.UIElements;

namespace ActionSequenceEditor.Views.UIToolkit
{
    /// <summary>将Inspector绘制委托给仍存在的发起窗口。</summary>
    [CustomEditor(typeof(UIToolkitInspectorTarget))]
    public sealed class UIToolkitSelectionInspector : Editor
    {
        /// <summary>为选中对象创建 UI Toolkit 属性界面。</summary>
        public override VisualElement CreateInspectorGUI() => ((UIToolkitInspectorTarget)target).Owner?.CreatePropertyView() ?? new Label("窗口已关闭");
    }
}
