using System;

namespace ActionSequenceEditor.Application
{
    /// <summary>自动保存只调度已有来源的作者会话，失败节流且不弹路径对话框。</summary>
    public sealed class SequenceAutoSave
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SequenceSession session;
        /// <summary>处理文档打开、保存和切换的服务。</summary>
        private readonly SequenceLifecycle lifecycle;
        /// <summary>提供编辑器时间的时钟。</summary>
        private readonly IEditorClock clock;
        /// <summary>上次检查自动保存条件的时刻。</summary>
        private double lastAttempt;
        /// <summary>供界面显示的最近保存时间。</summary>
        public DateTime LastSaved { get; private set; }

        /// <summary>用当前编辑的序列会话和处理文档打开、保存和切换的服务初始化 SequenceAutoSave。</summary>
        public SequenceAutoSave(SequenceSession session, SequenceLifecycle lifecycle, IEditorClock clock)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.lifecycle = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            lastAttempt = clock.Now; LastSaved = clock.LocalTime;
        }
        /// <summary>手动或自动保存成功后重置计时。</summary>
        public void RecordSaved() { lastAttempt = clock.Now; LastSaved = clock.LocalTime; }

        /// <summary>返回null表示本次没有保存请求；已提交但导入失败保留原用例结果。</summary>
        public SequenceOperationResult? Tick(double interval)
        {
            if (interval <= 0 || double.IsNaN(interval) || double.IsInfinity(interval)
                || session.IsEditing || session.Sequence == null || string.IsNullOrEmpty(session.Path))
                return null;
            var now = clock.Now;
            if (now < lastAttempt) { lastAttempt = now; return null; }
            if (now - lastAttempt < interval) return null;
            // 到期才比较文档内容；即使没有改动，也从本次检查重新计时。
            lastAttempt = now;
            if (!session.IsDirty) return null;
            var result = lifecycle.Save();
            if (result.Succeeded) RecordSaved();
            return result;
        }
    }
}
