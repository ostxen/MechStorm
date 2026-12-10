using System;
using ActionSequenceEditor.Model;

namespace ActionSequenceEditor.Application
{
    /// <summary>剪贴片段的类型与内容由存储适配器隔离，不暴露具体格式。</summary>
    public interface IFragmentCodec
    {
        /// <summary>记录当前内容供稍后读取或还原。</summary>
        string Capture(IDirectable item);
        /// <summary>从保存的内容恢复对象。</summary>
        IDirectable Restore(Type type, string snapshot);
    }

    /// <summary>创建目录由宿主控制，应用用例不发现或实例化未注册业务类型。</summary>
    public interface ISequenceFactory
    {
        /// <summary>创建调用方所需的实例。</summary>
        ActionSequence Create(Type type);
    }

    /// <summary>属性默认值涉及宿主对象类型，由适配器决定可构造能力。</summary>
    public interface IPropertyValueFactory
    {
        /// <summary>创建调用方所需的实例。</summary>
        object Create(Type type);
        /// <summary>复制当前内容供后续使用。</summary>
        object Copy(object value);
    }
}
