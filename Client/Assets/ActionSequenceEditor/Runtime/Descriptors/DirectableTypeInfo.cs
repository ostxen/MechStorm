using ActionSequenceEditor.Model;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ActionSequenceEditor
{
    /// <summary>缓存类型声明能力；锁定、启用和混合哨兵值仍由实例决定。</summary>
    public sealed class DirectableTypeInfo
    {
        /// <summary>避免重复反射查询的元数据缓存。</summary>
        private static readonly Dictionary<Type, DirectableTypeInfo> cache = new Dictionary<Type, DirectableTypeInfo>();
        /// <summary>展示或查找时使用的名称。</summary>
        public string Name { get; }
        /// <summary>菜单中显示的类型名。</summary>
        public string MenuName { get; }
        /// <summary>节点类型在菜单中的分类。</summary>
        public string Category { get; }
        /// <summary>用于绘制节点的颜色。</summary>
        public Color Color { get; }
        /// <summary>允许挂载此节点的父节点类型。</summary>
        public IReadOnlyList<Type> AttachableTypes { get; }
        /// <summary>是否限制同类节点的数量。</summary>
        public bool IsUnique { get; }
        /// <summary>是否为时间轴上的点片段。</summary>
        public bool IsSignal { get; }
        /// <summary>是否支持调整时长。</summary>
        public bool CanScale { get; }
        /// <summary>类型是否支持编辑淡入。</summary>
        public bool HasBlendIn { get; }
        /// <summary>类型是否支持编辑淡出。</summary>
        public bool HasBlendOut { get; }
        /// <summary>用菜单项或资源对应的类型初始化 DirectableTypeInfo。</summary>
        private DirectableTypeInfo(Type type)
        {
            var name = type.GetCustomAttribute<NameAttribute>(true)?.name;
            Name = name ?? type.Name; MenuName = name ?? TypeDisplayName.From(type);
            Category = type.GetCustomAttribute<CategoryAttribute>(true)?.category;
            Color = type.GetCustomAttribute<ColorAttribute>(true)?.Color ?? UnityEngine.Color.gray;
            var parents = type.GetCustomAttribute<AttachableAttribute>(true)?.Types;
            AttachableTypes = parents == null ? null : Array.AsReadOnly((Type[])parents.Clone());
            IsUnique = type.IsDefined(typeof(UniqueAttribute), true);
            IsSignal = typeof(PointClip).IsAssignableFrom(type);
            CanScale = WritableOverride(type, "Length");
            HasBlendIn = WritableOverride(type, "BlendIn"); HasBlendOut = WritableOverride(type, "BlendOut");
        }
        /// <summary>判断派生类型是否重写了可写属性。</summary>
        private static bool WritableOverride(Type type, string name)
        {
            var property = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
            return property != null && property.CanWrite && property.DeclaringType != typeof(ActionClip);
        }
        /// <summary>获取并复用指定成员或类型的元数据。</summary>
        public static DirectableTypeInfo For(Type type)
        {
            if (!cache.TryGetValue(type, out var info)) cache[type] = info = new DirectableTypeInfo(type);
            return info;
        }
    }
}
