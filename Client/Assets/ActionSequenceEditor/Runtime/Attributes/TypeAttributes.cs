using System;
using UnityEngine;

namespace ActionSequenceEditor
{
    /// <summary>
    /// 自定义名称
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class NameAttribute : Attribute
    {
        /// <summary>显示给用户的名称。</summary>
        public readonly string name;

        /// <summary>用显示给用户的名称初始化 NameAttribute。</summary>
        public NameAttribute(string name)
        {
            this.name = name;
        }
    }


    /// <summary>
    /// 指定类别
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class CategoryAttribute : Attribute
    {
        /// <summary>菜单中的分类路径。</summary>
        public readonly string category;

        /// <summary>用菜单中的分类路径初始化 CategoryAttribute。</summary>
        public CategoryAttribute(string category)
        {
            this.category = category;
        }
    }

    /// <summary>
    /// 指定描述
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class DescriptionAttribute : Attribute
    {
        /// <summary>类型在属性面板上显示的说明。</summary>
        public readonly string description;

        /// <summary>用类型在属性面板上显示的说明初始化 DescriptionAttribute。</summary>
        public DescriptionAttribute(string description)
        {
            this.description = description;
        }
    }

    /// <summary>
    /// 指定类型的图标
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class ShowIconAttribute : Attribute
    {
        /// <summary>节点图标的资源路径或内置名称。</summary>
        public readonly string iconPath;
        /// <summary>提供编辑器缩略图的类型。</summary>
        public readonly Type fromType;

        /// <summary>用节点图标的资源路径或内置名称初始化 ShowIconAttribute。</summary>
        public ShowIconAttribute(string iconPath)
        {
            this.iconPath = iconPath;
        }

        /// <summary>用提供编辑器缩略图的类型初始化 ShowIconAttribute。</summary>
        public ShowIconAttribute(Type fromType)
        {
            this.fromType = fromType;
        }
    }

    /// <summary>
    /// 指定显示的颜色
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class ColorAttribute : Attribute
    {
        /// <summary>用于绘制节点的颜色。</summary>
        public readonly Color Color;

        /// <summary>初始化 ColorAttribute 所需的状态。</summary>
        public ColorAttribute(float r, float g, float b, float a = 1)
        {
            Color = new Color(r, g, b, a);
        }
    }

    /// <summary>
    /// 指定附加类型
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class AttachableAttribute : Attribute
    {
        /// <summary>允许此节点挂载到的类型。</summary>
        public readonly Type[] Types;

        /// <summary>用可供用户选择的类型初始化 AttachableAttribute。</summary>
        public AttachableAttribute(params Type[] types)
        {
            this.Types = types;
        }
    }

    /// <summary>
    /// 组内唯一性
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class UniqueAttribute : Attribute
    {
    }
}