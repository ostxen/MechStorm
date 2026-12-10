using UnityEditor;
using ActionSequenceEditor.Presentation;

namespace ActionSequenceEditor.Views.IMGUI
{
    /// <summary>绘制轨道名称和公共字段，提交交由属性Presenter。</summary>
    public class TrackPropertyInspector : PropertyInspector
    {
        /// <summary>面板显示的节点或动作。</summary>
        private PropertyTargetState action => target;

        /// <summary>绘制属性面板并接收编辑输入。</summary>
        public override void OnInspectorGUI()
        {
            ShowCommonInspector();
        }


        /// <summary>绘制该节点共有的属性。</summary>
        protected void ShowCommonInspector(bool showBaseInspector = true)
        {
            var name = EditorGUILayout.DelayedTextField("Name", action.Name);
            if (name != action.Name) Presenter.Rename(action.Id, name);
            if (showBaseInspector)
            {
                base.OnInspectorGUI();
            }
        }
    }
}