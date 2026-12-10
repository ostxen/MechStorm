using System;
using ActionSequenceEditor.Presentation;

namespace ActionSequenceEditor.Views.UIToolkit
{
    /// <summary>将编辑器对话框请求转交给当前界面实现。</summary>
    internal sealed class EditorDialogAdapter : IEditorDialogs
    {
        /// <summary>让用户从候选资源中选择。</summary>
        public void Pick(ISequenceDialogCatalog catalog, Func<object, bool> selected) => SequencePickerWindow.ShowFor(catalog, selected);
        /// <summary>创建调用方所需的实例。</summary>
        public void Create(ISequenceDialogCatalog catalog, Func<Type, string, bool> create) => SequenceCreationWindow.ShowFor(catalog, create);
        /// <summary>按所选格式导出独立副本。</summary>
        public void Export(ISequenceDialogCatalog catalog, Func<string> name, Func<string, string, bool> export) => SequenceExportWindow.ShowFor(catalog, name, export);
        /// <summary>修改显示名称。</summary>
        public void Rename(string initialName, Action<string> submit) => RenameWindow.ShowFor(initialName, submit);
    }
}
