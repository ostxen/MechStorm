using System;
using ActionSequenceEditor.Presentation;

namespace ActionSequenceEditor.Views
{
    /// <summary>宿主只选择自己的交互实现，不向Presenter暴露窗口或控件。</summary>
    public interface IEditorDialogHost
    {
        /// <summary>为操作提供所需的用户对话框。</summary>
        IEditorDialogs Dialogs { get; }
    }
    /// <summary>定义文档和节点操作所需的编辑器对话框。</summary>
    public interface IEditorDialogs
    {
        /// <summary>让用户从候选资源中选择。</summary>
        void Pick(ISequenceDialogCatalog catalog, Func<object, bool> selected);
        /// <summary>创建调用方所需的实例。</summary>
        void Create(ISequenceDialogCatalog catalog, Func<Type, string, bool> create);
        /// <summary>按所选格式导出独立副本。</summary>
        void Export(ISequenceDialogCatalog catalog, Func<string> name, Func<string, string, bool> export);
        /// <summary>修改显示名称。</summary>
        void Rename(string initialName, Action<string> submit);
    }
}
