using System;
using UnityEditor;
using ActionSequenceEditor.Presentation;

namespace ActionSequenceEditor.Views
{
    /// <summary>原生交互仅收集选择与回调，不保存、切换会话或构造临时Presenter。</summary>
    internal sealed class SequenceInteraction : ISequenceInteraction
    {
        /// <summary>取得当前文档的显示名称。</summary>
        private readonly Func<string> getSourceName;
        /// <summary>保存成功后的通知回调。</summary>
        private readonly Action saved;
        /// <summary>提供保存路径选择对话框的回调。</summary>
        private readonly Func<bool, string> chooseSavePath;
        /// <summary>提供可选类型或格式的目录。</summary>
        private readonly ISequenceDialogCatalog catalog;
        /// <summary>用于向用户询问或选择的对话框。</summary>
        private readonly IEditorDialogs dialogs;
        /// <summary>用取得当前文档的显示名称和保存成功后的通知回调初始化 SequenceInteraction。</summary>
        public SequenceInteraction(Func<string> getSourceName, Action saved, Func<bool, string> chooseSavePath, ISequenceDialogCatalog catalog, IEditorDialogs dialogs)
        {
            this.dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.getSourceName = getSourceName; this.saved = saved;
            this.chooseSavePath = chooseSavePath ?? (saveAs => EditorUtility.SaveFilePanelInProject(
                saveAs ? EditorText.SaveAs : EditorText.Save, getSourceName(), "json", EditorText.NewPathHint, catalog.DefaultSaveDirectory));
        }
        /// <summary>让用户选择保存位置。</summary>
        public string ChooseSavePath(bool saveAs) => chooseSavePath(saveAs);
        /// <summary>让用户选择要打开的文档。</summary>
        public void PickDocument(Func<object, bool> selected) => dialogs.Pick(catalog, selected);
        /// <summary>请求创建一个新的序列文档。</summary>
        public void CreateDocument(Func<Type, string, bool> create) => dialogs.Create(catalog, create);
        /// <summary>询问用户如何处理未保存的修改。</summary>
        public SequenceSwitchChoice ConfirmSwitch(bool dirty)
        {
            if (!dirty) return SequenceSwitchChoice.Discard;
            var choice = EditorUtility.DisplayDialogComplex(EditorText.UnsavedChanges, EditorText.SaveBeforeSwitch, EditorText.Save, EditorText.TipsCancel, EditorText.Discard);
            return choice == 0 ? SequenceSwitchChoice.Save : choice == 2 ? SequenceSwitchChoice.Discard : SequenceSwitchChoice.Cancel;
        }
        /// <summary>打开格式和路径选择窗口。</summary>
        public void ShowExport(Func<string, string, bool> export) => dialogs.Export(catalog, getSourceName, export);
        /// <summary>通知视图或宿主文档已保存。</summary>
        public void Saved() => saved();
        /// <summary>撤回上一次可撤销的编辑。</summary>
        public void Undo(bool redo) { if (redo) UnityEditor.Undo.PerformRedo(); else UnityEditor.Undo.PerformUndo(); }
    }
}
