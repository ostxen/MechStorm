using System;
using System.Linq;
using ActionSequenceEditor.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

namespace ActionSequenceEditor.Views.UIToolkit
{
    /// <summary>选择序列类型和路径以创建文档。</summary>
    public sealed class SequenceCreationWindow : DialogWindowBase
    {
        /// <summary>提供可选类型或格式的目录。</summary>
        private ISequenceDialogCatalog catalog;
        /// <summary>按用户选择创建文档的回调。</summary>
        private Func<Type, string, bool> tryCreate;
        /// <summary>可供用户选择的类型。</summary>
        private Type[] types;
        /// <summary>为指定目标打开窗口。</summary>
        public static void ShowFor(ISequenceDialogCatalog catalog, Func<Type, string, bool> tryCreate)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            if (tryCreate == null) throw new ArgumentNullException(nameof(tryCreate));
            var window = CreateInstance<SequenceCreationWindow>();
            window.catalog = catalog; window.tryCreate = tryCreate;
            window.titleContent = new GUIContent(EditorText.CreateSequence);
            window.minSize = new Vector2(360, 150);
            var bounds = UnityEditor.EditorGUIUtility.GetMainWindowPosition();
            window.position = new Rect(bounds.center - window.minSize / 2, window.minSize);
            window.ShowUtility();
        }
        /// <summary>构建窗口的 UI Toolkit 控件树。</summary>
        public void CreateGUI()
        {
            if (tryCreate == null) { LostBinding(); return; }
            Begin(EditorText.CreateSequence);
            types = catalog.CreationTypes();
            if (types.Length == 0) { rootVisualElement.Add(new HelpBox(EditorText.NoResourceTypes, HelpBoxMessageType.Warning)); return; }
            var selected = 0;
            if (types.Length > 1)
            {
                var names = types.Select(type => types.Count(other => SequenceCreationPrompt.TypeName(other) == SequenceCreationPrompt.TypeName(type)) > 1
                ? SequenceCreationPrompt.TypeName(type) + " (" + type.FullName + ")" : SequenceCreationPrompt.TypeName(type)).ToList();
                var choice = new DropdownField(EditorText.CreationTypeLabel, names, 0) { name = "document-type" };
                choice.RegisterValueChangedCallback(_ => selected = choice.index);
                rootVisualElement.Add(choice);
            }
            var name = new TextField(EditorText.CreationNameLabel) { value = "NewAction", name = "document-name" };
            rootVisualElement.Add(name);
            Finish(EditorText.CreateAssetConfirm, () =>
            {
                if (Submit(types[selected], name.value)) Close();
            });
        }
        /// <summary>确认本次输入并交给调用方。</summary>
        internal bool Submit(Type type, string name, Func<string, string> choosePath = null, Func<Type, string, bool> confirm = null)
            => SequenceCreationPrompt.Submit(catalog, type, name, tryCreate, choosePath, confirm);
        /// <summary>窗口停用时解除绑定并释放状态。</summary>
        private void OnDisable() { tryCreate = null; catalog = null; types = null; }
    }
}
