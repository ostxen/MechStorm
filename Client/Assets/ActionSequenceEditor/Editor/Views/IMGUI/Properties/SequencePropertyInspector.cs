using UnityEditor;

namespace ActionSequenceEditor.Views.IMGUI
{
    /// <summary>文档公共信息以只读值显示，业务字段仍由统一属性控件绘制。</summary>
    public class SequencePropertyInspector : PropertyInspector
    {
        /// <summary>绘制属性面板并接收编辑输入。</summary>
        public override void OnInspectorGUI()
        {
            EditorGUILayout.LabelField("Length", Presenter.SequenceLength.ToString());
            base.OnInspectorGUI();
        }
    }
}