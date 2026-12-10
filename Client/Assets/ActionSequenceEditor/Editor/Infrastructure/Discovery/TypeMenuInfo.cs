using System;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>菜单消费的类型说明副本，不持有业务实例或共享可写类型目录。</summary>
    public struct TypeMenuInfo
    {
        /// <summary>菜单项或资源对应的类型。</summary>
        public Type type;
        /// <summary>显示给用户的名称。</summary>
        public string name;
        /// <summary>菜单中的分类路径。</summary>
        public string category;
        /// <summary>允许挂载此节点的父节点类型。</summary>
        public Type[] attachableTypes;
        /// <summary>同类型节点是否只能添加一次。</summary>
        public bool isUnique;
    }
}
