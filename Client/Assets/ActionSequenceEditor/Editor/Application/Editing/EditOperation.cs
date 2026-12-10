using System;

namespace ActionSequenceEditor.Application
{
    /// <summary>执行前重新校验同一操作，变更由会话统一撤销与回滚。</summary>
    public sealed class EditOperation
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SequenceSession session;
        /// <summary>操作在界面或撤销记录中显示的名称。</summary>
        private readonly string label;
        /// <summary>执行前检查操作是否允许的回调。</summary>
        private readonly Func<string> validate;
        /// <summary>实际应用更改的回调。</summary>
        private readonly Action execute;
        /// <summary>用当前编辑的序列会话和操作在界面或撤销记录中显示的名称初始化 EditOperation。</summary>
        public EditOperation(SequenceSession session, string label, Func<string> validate, Action execute)
        { this.session = session; this.label = label; this.validate = validate; this.execute = execute; }
        /// <summary>当前条件下是否允许执行。</summary>
        public bool CanExecute(out string reason) { reason = validate(); return reason == null; }
        /// <summary>校验并执行编辑操作。</summary>
        public void Execute()
        {
            if (!CanExecute(out var reason)) throw new InvalidOperationException(reason);
            session.Edit(label, () =>
            {
                if (!CanExecute(out reason)) throw new InvalidOperationException(reason);
                execute();
            });
        }
    }
}
