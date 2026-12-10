using System;
using ActionSequenceEditor.Presentation;

namespace ActionSequenceEditor.Composition
{
    /// <summary>组合根只连接显式依赖，文档操作顺序由Presenter负责。</summary>
    public static class SequencePresenterComposition
    {
        /// <summary>创建调用方所需的实例。</summary>
        public static SequencePresenter Create(Application.SequenceSession session, Application.SequenceLifecycle lifecycle,
            ISequenceNavigation navigation, Func<string> getSourceName, Action saved, Func<bool, string> chooseSavePath = null, Views.IEditorDialogs dialogs = null, Func<string> saveDirectory = null)
            => new SequencePresenter(session, lifecycle, new ActionSequenceEditor.Views.SequenceInteraction(getSourceName, saved, chooseSavePath,
                new Infrastructure.SequenceDialogCatalog(saveDirectory), dialogs ?? new Views.IMGUI.EditorDialogAdapter()), navigation);
        /// <summary>为保存按钮构建可用操作菜单。</summary>
        public static void PopulateSaveMenu(SequencePresenter sequencePresenter, Action<string, Action> add)
        {
            add(EditorText.Save, () => sequencePresenter.Invoke(SequenceIntent.Save));
            add(EditorText.SaveAs, () => sequencePresenter.Invoke(SequenceIntent.SaveAs));
            add(EditorText.Export, () => sequencePresenter.Invoke(SequenceIntent.Export));
        }
    }
}