using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ActionSequenceEditor.Views.UIToolkit
{
    /// <summary>异常留在发起窗口；域重载失去回调后关闭，不回退到全局会话。</summary>
    public abstract class DialogWindowBase : EditorWindow
    {
        /// <summary>最近一次操作失败的原因。</summary>
        private HelpBox error;
        /// <summary>设置弹窗标题并准备内容区域。</summary>
        protected void Begin(string title)
        {
            titleContent = new GUIContent(title);
            rootVisualElement.Clear();
            rootVisualElement.style.paddingLeft = rootVisualElement.style.paddingRight = 8;
            rootVisualElement.style.paddingTop = rootVisualElement.style.paddingBottom = 8;
            error = new HelpBox("", HelpBoxMessageType.Error) { name = "dialog-error" };
            error.style.display = DisplayStyle.None;
            rootVisualElement.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Escape) return;
                evt.StopPropagation(); Close();
            }, TrickleDown.TrickleDown);
        }
        /// <summary>添加错误提示和确认操作。</summary>
        protected void Finish(string title, Action submit)
        {
            rootVisualElement.Add(error);
            rootVisualElement.Add(new Button(() => Run(submit)) { text = title, name = "dialog-submit" });
            rootVisualElement.Add(new Button(Close) { text = EditorText.TipsCancel, name = "dialog-cancel" });
        }
        /// <summary>在当前宿主上下文执行操作。</summary>
        protected void Run(Action action)
        {
            try { action(); }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or System.IO.IOException or System.IO.InvalidDataException or UnauthorizedAccessException)
            { error.text = exception.Message; error.style.display = DisplayStyle.Flex; return; }
            error.style.display = DisplayStyle.None;
        }
        /// <summary>处理弹窗失去宿主绑定的情况。</summary>
        protected void LostBinding() => Close();
    }
}
