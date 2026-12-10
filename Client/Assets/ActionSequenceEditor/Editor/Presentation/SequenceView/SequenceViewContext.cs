using System;
using ActionSequenceEditor.Presentation;

namespace ActionSequenceEditor
{
    /// <summary>扩展只捕获显示值，不取得作者图、路径或默认宿主。</summary>
    public sealed class SequenceViewContext
    {
        /// <summary>读取显示快照的回调。</summary>
        private readonly Func<SequenceViewSnapshot> capture;
        /// <summary>记录当前内容供稍后读取或还原。</summary>
        public SequenceViewSnapshot Capture() => capture();

        /// <summary>用读取显示快照的回调初始化 SequenceViewContext。</summary>
        public SequenceViewContext(Func<SequenceViewSnapshot> capture)
        {
            this.capture = capture ?? throw new ArgumentNullException(nameof(capture)); 
            
        }
    }
}
