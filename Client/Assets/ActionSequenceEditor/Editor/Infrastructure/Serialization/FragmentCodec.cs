using System;
using ActionSequenceEditor.Application;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>片段独立编码，不携带所属文档或窗口引用。</summary>
    public sealed class FragmentCodec : IFragmentCodec
    {
        /// <summary>记录当前内容供稍后读取或还原。</summary>
        public string Capture(IDirectable item) => SequenceCopy.CaptureFragment(item);
        /// <summary>从保存的内容恢复对象。</summary>
        public IDirectable Restore(Type type, string snapshot) => SequenceCopy.RestoreFragment(type, snapshot);
    }

}
