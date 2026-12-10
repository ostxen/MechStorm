using UnityEditor;
using UnityEngine;

namespace ActionSequenceEditor.Samples
{
    /// <summary>为 IMGUI 工具栏提供样例预览入口。</summary>
    [IMGUIToolBarFor(typeof(SampleSequence))]
    public sealed class SampleImguiToolBar : IMGUIToolBar
    {
        /// <summary>绘制当前 IMGUI 界面并处理输入。</summary>
        public override void OnGUI(SequenceViewContext context)
        {
            if (GUILayout.Button(EditorText.PreviewTitle, EditorStyles.toolbarButton))
                SamplePreviewWindow.ShowFor(context);
        }
    }
}

