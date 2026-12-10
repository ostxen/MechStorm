using ActionSequenceEditor.Model;
using System;

namespace ActionSequenceEditor.Application
{
    /// <summary>剪贴板归共享会话，窗口只发送复制或粘贴意图。</summary>
    public sealed class ClipboardState
    {
        /// <summary>用于还原内容的快照。</summary>
        public string Snapshot { get; internal set; }
        /// <summary>值对应的实际类型。</summary>
        public Type Type { get; internal set; }
        /// <summary>剪切完成前保留的源节点。</summary>
        public IDirectable CutSource { get; internal set; }
        /// <summary>剪贴板保存的内容。</summary>
        public IDirectable Item { get; set; }
        /// <summary>粘贴成功后是否需要移除源节点。</summary>
        public bool IsCut { get; set; }
    }
}
