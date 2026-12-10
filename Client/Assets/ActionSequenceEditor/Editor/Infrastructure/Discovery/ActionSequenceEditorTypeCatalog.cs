using System;
using System.Collections.Generic;
using System.Linq;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>编辑器产品目录仅发现可发布类型，缓存结果不向调用者暴露可写数组。</summary>
    public static class ActionSequenceEditorTypeCatalog
    {
        /// <summary>按类型保存的菜单项。</summary>
        private static readonly Dictionary<Type, TypeMenuInfo[]> menus = new Dictionary<Type, TypeMenuInfo[]>();
        /// <summary>预览实现与节点类型的绑定表。</summary>
        private static readonly Dictionary<Type, Type> previewBindings = new Dictionary<Type, Type>();
        /// <summary>查找目标节点适用的预览实现。</summary>
        public static Type ResolvePreview(IEnumerable<Type> candidates, Type target)
        {
            var matches = candidates.Where(type => !type.IsAbstract && !type.ContainsGenericParameters && type.GetCustomAttributes(typeof(CustomPreviewAttribute), true)
                .Cast<CustomPreviewAttribute>().Any(attribute => attribute.PreviewType == target)).Distinct().ToArray();
            var best = matches.Where(type => !matches.Any(other => type != other && type.IsAssignableFrom(other))).ToArray();
            if (best.Length > 1) throw new InvalidOperationException("ActionSequenceEditor预览扩展冲突：" + target.AssemblyQualifiedName + " => "
                + string.Join("; ", best.Select(type => type.AssemblyQualifiedName).OrderBy(name => name)));
            return best.SingleOrDefault();
        }
        /// <summary>创建与目标节点类型匹配的预览。</summary>
        public static SequenceNodePreview CreatePreview(Type target)
        {
            if (!previewBindings.TryGetValue(target, out var type))
                previewBindings[target] = type = ResolvePreview(DerivedFrom(typeof(SequenceNodePreview)).Select(info => info.type), target);
            return type == null ? null : (SequenceNodePreview)Activator.CreateInstance(type);
        }
        /// <summary>列出给定基类的可选派生类型。</summary>
        public static List<TypeMenuInfo> DerivedFrom(Type baseType)
        {
            if (!menus.TryGetValue(baseType, out var items))
            {
                items = TypeDiscovery.GetImplementationsOf(baseType)
                    .Where(t => ProductTypeFilter.Includes(t) && !t.ContainsGenericParameters && !t.IsDefined(typeof(ObsoleteAttribute), true))
                    .Select(t =>
                    {
                        var info = DirectableTypeInfo.For(t);
                        return new TypeMenuInfo { type = t, name = info.MenuName, category = info.Category,
                            attachableTypes = info.AttachableTypes?.ToArray(), isUnique = info.IsUnique };
                    }).OrderBy(i => i.name).ThenBy(i => i.category).ToArray();
                menus[baseType] = items;
            }
            // 各菜单可以调整自己的列表，不能改变共享目录缓存。
            return items.Select(i => new TypeMenuInfo { type = i.type, name = i.name, category = i.category,
                attachableTypes = i.attachableTypes == null ? null : (Type[])i.attachableTypes.Clone(), isUnique = i.isUnique }).ToList();
        }
    }
}
