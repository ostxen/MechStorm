using System;
using System.Runtime.ExceptionServices;
using ActionSequenceEditor.Application;

namespace ActionSequenceEditor.Presentation
{
    /// <summary>文档按钮、菜单和快捷键共用的意图协调，不承担路径存储实现。</summary>
    public sealed class SequencePresenter
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SequenceSession session;
        /// <summary>处理文档打开、保存和切换的服务。</summary>
        private readonly SequenceLifecycle lifecycle;
        /// <summary>处理用户选择及对话框的入口。</summary>
        private readonly ISequenceInteraction interaction;
        /// <summary>打开或切换文档的入口。</summary>
        private readonly ISequenceNavigation navigation;
        /// <summary>当前文档是否有未保存的修改。</summary>
        public bool Dirty => session.IsDirty;
        /// <summary>提供文档路径，资源尚未导入时也能显示正确文件名。</summary>
        internal string DocumentPath => session.Path;
        /// <summary>当前是否已载入序列。</summary>
        public bool HasSequence => session.Sequence != null;
        /// <summary>当前序列的实际类型。</summary>
        public Type SequenceType => session.Sequence?.GetType();
        /// <summary>状态变化时通知订阅方。</summary>
        public event Action Changed { add => session.Changed += value; remove => session.Changed -= value; }
        /// <summary>用当前编辑的序列会话和处理文档打开、保存和切换的服务初始化 SequencePresenter。</summary>
        public SequencePresenter(SequenceSession session, SequenceLifecycle lifecycle, ISequenceInteraction interaction, ISequenceNavigation navigation)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.lifecycle = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
            this.interaction = interaction ?? throw new ArgumentNullException(nameof(interaction));
            this.navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
        }

        /// <summary>执行用户选择的操作。</summary>
        public void Invoke(SequenceIntent intent)
        {
            // 切换也不能隐式结束另一窗口持有的作者手势。
            if (session.IsEditing && (intent == SequenceIntent.Create || intent == SequenceIntent.Open || intent == SequenceIntent.Close))
                throw new InvalidOperationException("请先完成或取消当前编辑，再切换文档。");
            switch (intent)
            {
                case SequenceIntent.Create: interaction.CreateDocument(Create); break;
                case SequenceIntent.Open: interaction.PickDocument(OpenPicked); break;
                case SequenceIntent.Close: if (ConfirmSwitch()) navigation.Close(); break;
                case SequenceIntent.Save: Save(false); break;
                case SequenceIntent.SaveAs: Save(true); break;
                case SequenceIntent.Export: RequireExport(); interaction.ShowExport(Export); break;
                case SequenceIntent.Undo: interaction.Undo(false); break;
                case SequenceIntent.Redo: interaction.Undo(true); break;
                default: throw new ArgumentOutOfRangeException(nameof(intent));
            }
        }
        /// <summary>询问用户如何处理未保存的修改。</summary>
        public bool ConfirmSwitch()
        {
            RequireSwitch();
            var choice = interaction.ConfirmSwitch(session.IsDirty);
            if (choice == SequenceSwitchChoice.Cancel) return false;
            if (choice == SequenceSwitchChoice.Save) Save(false);
            RequireSwitch();
            return choice == SequenceSwitchChoice.Discard || !session.IsDirty;
        }
        /// <summary>检查是否允许离开当前文档。</summary>
        private void RequireSwitch()
        {
            if (session.IsEditing) throw new InvalidOperationException("请先完成或取消当前编辑，再切换文档。");
        }
        /// <summary>打开用户选中的序列资源。</summary>
        public bool OpenPicked(object source)
        {
            RequireSwitch();
            return navigation.OpenPicked(source, ConfirmSwitch);
        }
        /// <summary>活动编辑拒绝在选择路径前发生，取消不写盘也不推进保存标记。</summary>
        private void Save(bool saveAs)
        {
            if (session.IsEditing) throw new InvalidOperationException("请先完成或取消当前编辑，再保存。");
            var path = saveAs || string.IsNullOrEmpty(session.Path) ? interaction.ChooseSavePath(saveAs) : session.Path;
            if (string.IsNullOrEmpty(path)) return;
            var result = saveAs ? lifecycle.SaveAs(path) : lifecycle.Save(path);
            if (!result.Succeeded) ExceptionDispatchInfo.Capture(result.Exception).Throw();
            interaction.Saved();
        }
        /// <summary>放弃未保存的修改。</summary>
        public void Discard() => session.DiscardChanges();

        /// <summary>在导出前检查文档状态。</summary>
        public void RequireExport()
        {
            if (!HasSequence) throw new InvalidOperationException("没有打开的文档。");
            if (session.IsEditing) throw new InvalidOperationException("请先完成或取消当前编辑，再导出。");
        }
        /// <summary>按所选格式导出独立副本。</summary>
        public bool Export(string target, string formatId)
        {
            var result = lifecycle.Export(target, formatId);
            if (!result.Succeeded && !result.Cancelled) ExceptionDispatchInfo.Capture(result.Exception).Throw();
            return result.Succeeded;
        }
        /// <summary>创建调用方所需的实例。</summary>
        public bool Create(Type type, string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            if (!ConfirmSwitch()) return false;
            var result = lifecycle.Create(type, path);
            if (!result.Succeeded && !result.Cancelled) ExceptionDispatchInfo.Capture(result.Exception).Throw();
            if (result.Succeeded) navigation.OpenPath(path);
            return result.Succeeded;
        }
    }
}
