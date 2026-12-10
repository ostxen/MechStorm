using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ActionSequenceEditor.Views.UIToolkit
{
    /// <summary>接收并确认节点的新名称。</summary>
    public sealed class RenameWindow : DialogWindowBase
    {
        /// <summary>打开窗口时回填的原名称。</summary>
        private string initialName;
        /// <summary>确认输入后调用的回调。</summary>
        private Action<string> submit;
        /// <summary>为指定目标打开窗口。</summary>
        public static void ShowFor(string initialName, Action<string> submit)
        {
            if (submit == null) throw new ArgumentNullException(nameof(submit));
            var window = CreateInstance<RenameWindow>(); window.initialName = initialName; window.submit = submit;
            window.minSize = new Vector2(350, 110); window.ShowUtility();
        }
        /// <summary>构建窗口的 UI Toolkit 控件树。</summary>
        public void CreateGUI()
        {
            if (submit == null) { LostBinding(); return; }
            Begin(EditorText.Rename);
            var name = new TextField(EditorText.Rename) { value = initialName, name = "rename-name" };
            rootVisualElement.Add(name);
            Action confirm = () => { submit(name.value); Close(); };
            Finish(EditorText.TipsConfirm, confirm);
            name.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter) return;
                evt.StopPropagation(); Run(confirm);
            });
            name.schedule.Execute(name.Focus);
        }
        /// <summary>窗口停用时解除绑定并释放状态。</summary>
        private void OnDisable() { submit = null; initialName = null; }
    }
}
