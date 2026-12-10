using System;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Serialization;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>Unity 对象默认空引用，普通可构造值按其声明类型创建。</summary>
    public sealed class PropertyValueFactory : IPropertyValueFactory
    {
        /// <summary>执行转换所需的类型和资源上下文。</summary>
        private readonly SequenceFormatContext context;
        /// <summary>用执行转换所需的类型和资源上下文初始化 PropertyValueFactory。</summary>
        public PropertyValueFactory(SequenceFormatContext context = null) { this.context = context; }
        /// <summary>可变业务值沿用受控字段转换，Unity资源引用保留身份。</summary>
        public object Copy(object value)
        {
            if (value == null || value is string || value is UnityEngine.Object) return value;
            var type = value.GetType();
            if (type.IsValueType && !ContainsMutableReference(type)) return value;
            var format = context ?? SequenceFormats.Context;
            return JsonValueConverter.Restore(JsonValueConverter.Capture(value, type, format), type, format);
        }
        /// <summary>struct按值传递不等于深拷贝；其内部列表、数组和业务对象仍需隔离。</summary>
        private static bool ContainsMutableReference(Type type)
        {
            if (type.IsPrimitive || type.IsEnum || type == typeof(string) || typeof(UnityEngine.Object).IsAssignableFrom(type)) return false;
            if (!type.IsValueType) return true;
            return Array.Exists(JsonValueConverter.Fields(type), field => ContainsMutableReference(field.FieldType));
        }
        /// <summary>创建调用方所需的实例。</summary>
        public object Create(Type type)
        {
            if (type == typeof(string)) return "";
            if (typeof(UnityEngine.Object).IsAssignableFrom(type)) return null;
            if (type.IsAbstract || type.IsInterface || !type.IsValueType && type.GetConstructor(Type.EmptyTypes) == null) return null;
            return Activator.CreateInstance(type);
        }
    }
}
