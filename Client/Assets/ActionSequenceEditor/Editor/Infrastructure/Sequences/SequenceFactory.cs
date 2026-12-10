using System;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Model;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>类型目录检查先于业务构造，避免菜单或保存发现执行未知构造器。</summary>
    public sealed class SequenceFactory : ISequenceFactory
    {
        /// <summary>判断给定类型能否实例化。</summary>
        public static bool CanCreate(Type type) => type != null && typeof(ActionSequence).IsAssignableFrom(type)
            && !type.IsAbstract && !type.ContainsGenericParameters && type.GetConstructor(Type.EmptyTypes) != null
            && SequenceFormats.Context.ContainsType(type);

        /// <summary>创建调用方所需的实例。</summary>
        public ActionSequence Create(Type type)
        {
            if (!CanCreate(type)) throw new ArgumentException("不能创建此序列类型。", nameof(type));
            return (ActionSequence)Activator.CreateInstance(type);
        }
    }
}
