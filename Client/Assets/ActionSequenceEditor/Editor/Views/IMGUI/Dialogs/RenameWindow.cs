using System;
using UnityEditor;
using UnityEngine;

namespace ActionSequenceEditor.Views.IMGUI
{
    /// <summary>收集名称并交回调用者，不直接修改作者图。</summary>
    public sealed class RenameWindow : EditorWindow
    {
        /// <summary>用户输入的新名称。</summary>
        private string newName;
        /// <summary>最近一次操作失败的原因。</summary>
        private string error;
        /// <summary>确认后应用新名称的回调。</summary>
        private Action<string> rename;
        /// <summary>打开窗口并显示当前内容。</summary>
        public static void Show(string initialName, Action<string> rename)
        {
            if (rename == null) throw new ArgumentNullException(nameof(rename));
            var window = CreateInstance<RenameWindow>(); window.newName = initialName; window.rename = rename;
            window.titleContent = new GUIContent("重命名"); window.ShowUtility(); window.position = new Rect(200, 200, 350, 80);
        }
        /// <summary>绘制当前 IMGUI 界面并处理输入。</summary>
        private void OnGUI()
        {
            newName = EditorGUILayout.TextField("名称", newName);
            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
            if (GUILayout.Button("确定"))
            {
                try { rename(newName); Close(); }
                catch (ExitGUIException) { throw; }
                catch (Exception exception) { error = exception.Message; }
            }
        }
    }
}
