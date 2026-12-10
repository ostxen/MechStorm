using System;

namespace ActionSequenceEditor
{
    /// <summary>
    /// 指定属性字段或下拉选项显示的名称，不改变字段名或常量值。
    /// </summary>
    [AttributeUsage(AttributeTargets.All, Inherited = false)]
    public sealed class MenuNameAttribute : Attribute
    {
        /// <summary>用显示给用户的名称初始化 MenuNameAttribute。</summary>
        public MenuNameAttribute(string name)
        {
            showName = name;
        }

        /// <summary>用于界面显示的名称。</summary>
        public string showName;
    }

    /// <summary>
    /// 从指定类型的公开 int 常量生成下拉选项；字段保存常量值，而不是选项下标。
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class OptionParamAttribute : Attribute
    {
        /// <summary>提供整数选项常量的类型。</summary>
        public Type classType;

        /// <summary>用菜单项或资源对应的类型初始化 OptionParamAttribute。</summary>
        public OptionParamAttribute(Type type)
        {
            classType = type;
        }
    }

    /// <summary>
    /// 按数值从小到大排列选项。未标注的常量使用排序值 99。
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class OptionSortAttribute : Attribute
    {
        /// <summary>决定选项显示顺序的数值。</summary>
        public int sort;

        /// <summary>用决定选项显示顺序的数值初始化 OptionSortAttribute。</summary>
        public OptionSortAttribute(int sort)
        {
            this.sort = sort;
        }
    }

    /// <summary>
    /// 当同一对象上指定的公开字段匹配任一给定值时显示此字段，不改变其保存值。
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class OptionRelateParamAttribute : Attribute
    {
        /// <summary>控制当前字段显隐的关联字段名。</summary>
        public string argsName;
        /// <summary>允许显示当前字段的关联值。</summary>
        public object[] argsValue;

        /// <summary>用显示给用户的名称和创建和复制字段值所用的服务初始化 OptionRelateParamAttribute。</summary>
        public OptionRelateParamAttribute(string name, params object[] values)
        {
            argsName = name;
            argsValue = values;
        }
    }

    /// <summary>
    /// 为路径字段指定资源选择器的对象类型；选择结果是路径，不是对象引用。
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class SelectObjectPathAttribute : Attribute
    {
        /// <summary>菜单项或资源对应的类型。</summary>
        public Type type;

        /// <summary>用菜单项或资源对应的类型初始化 SelectObjectPathAttribute。</summary>
        public SelectObjectPathAttribute(Type type)
        {
            this.type = type;
        }
    }
}