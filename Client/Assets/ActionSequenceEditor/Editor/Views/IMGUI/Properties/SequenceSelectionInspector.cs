using UnityEngine;
using UnityEditor;
using ActionSequenceEditor.Presentation;

namespace ActionSequenceEditor.Views.IMGUI
{
    /// <summary>Inspector桥只拥有本次选中对象的原生适配，图替换后释放旧引用。</summary>
    [CustomEditor(typeof(InspectorSelectionTarget))]
    public class SequenceSelectionInspector : Editor
    {
        /// <summary>驱动本视图的控制器。</summary>
        private PropertyPresenter presenter;
        /// <summary>分别标识序列本身和当前选中节点。</summary>
        private PropertyTargetState sequenceTarget, selectionTarget;
        /// <summary>分别展示序列属性和选中节点属性。</summary>
        private PropertyInspector sequenceView, selectionView;
        /// <summary>面板当前是否展开。</summary>
        private bool expanded = true;

        /// <summary>域重载恢复的Editor可能仍指向旧类型或已销毁代理，不能强制转换。</summary>
        private void OnEnable() => presenter = target is InspectorSelectionTarget proxy && proxy != null ? proxy.CreatePresenter() : null;
        /// <summary>窗口停用时解除绑定并释放状态。</summary>
        private void OnDisable()
        {
            sequenceView?.CancelInput(); selectionView?.CancelInput(); presenter?.CancelDraft();
            sequenceView = selectionView = null; sequenceTarget = selectionTarget = null; presenter = null;
        }
        /// <summary>绘制属性面板的标题区域。</summary>
        protected override void OnHeaderGUI() => GUILayout.Space(18);

        /// <summary>绘制属性面板并接收编辑输入。</summary>
        public override void OnInspectorGUI()
        {
            if (presenter != null)
                foreach (var issue in presenter.CaptureIssues())
                    if (GUILayout.Button(issue.Message)) presenter.SelectIssue(issue);
            var nextSelectionTarget = presenter?.CaptureSelectionTarget();
            var nextSequenceTarget = presenter?.CaptureSequenceTarget();
            if (nextSelectionTarget == null)
            {
                sequenceView?.CancelInput(); selectionView?.CancelInput();
                sequenceView = selectionView = null; sequenceTarget = selectionTarget = null;
                EditorGUILayout.HelpBox(EditorText.NoSelection, MessageType.Info); return;
            }
            if (!ReferenceEquals(sequenceTarget?.Id.ViewKey, nextSequenceTarget?.Id.ViewKey))
            {
                sequenceView?.CancelInput(); selectionView?.CancelInput();
                sequenceView = nextSequenceTarget == null ? null : PropertyInspector.CreateFor(nextSequenceTarget.Type);
                sequenceView?.Bind(presenter);
                selectionTarget = null; selectionView = null;
            }
            if (!ReferenceEquals(selectionTarget?.Id.ViewKey, nextSelectionTarget.Id.ViewKey))
            {
                selectionView?.CancelInput();
                selectionView = PropertyInspector.CreateFor(nextSelectionTarget.Type);
                selectionView.Bind(presenter);
            }
            sequenceTarget = nextSequenceTarget; selectionTarget = nextSelectionTarget;
            sequenceView?.SetTarget(sequenceTarget); selectionView?.SetTarget(selectionTarget);
            var color = GUI.color;
            var richText = GUI.skin.label.richText;
            try
            {
                GUI.skin.GetStyle("label").richText = true;
                GUILayout.Space(5);
                using (new EditorGUI.DisabledScope(selectionTarget.Locked))
                {
                    expanded = EditorGUILayout.Foldout(expanded, string.Format(EditorText.InsBaseInfo, sequenceTarget.Title), true);
                    if (expanded) sequenceView?.OnInspectorGUI();
                    EditorGUIControls.BoldSeparator();
                    if (selectionTarget != null)
                    {
                        EditorGUILayout.LabelField(selectionTarget.Title, EditorStyles.boldLabel);
                        var description = selectionTarget.Description;
                        if (!string.IsNullOrEmpty(description)) EditorGUILayout.HelpBox(description, MessageType.None);
                    }
                    selectionView?.OnInspectorGUI();
                }
            }
            finally { GUI.color = color; GUI.skin.label.richText = richText; }
            Repaint();
        }
    }
}