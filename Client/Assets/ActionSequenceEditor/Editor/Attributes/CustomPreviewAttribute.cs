using System;

namespace ActionSequenceEditor
{
    /// <summary>将编辑器预览实现绑定到指定的序列节点类型。</summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class CustomPreviewAttribute : Attribute
    {
        /// <summary>与预览实现绑定的节点类型。</summary>
        public Type PreviewType;

        /// <summary>指定此预览实现处理的节点类型。</summary>
        public CustomPreviewAttribute(Type type)
        {
            PreviewType = type;
        }
    }
}
