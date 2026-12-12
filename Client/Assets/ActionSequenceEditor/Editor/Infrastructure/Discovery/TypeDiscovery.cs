using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>从已加载的程序集中发现指定类型的公开、非抽象实现。</summary>
    internal static class TypeDiscovery
    {
        /// <summary>可供类型发现使用的程序集。</summary>
        private static Assembly[] loadedAssemblies;
        /// <summary>按基类缓存的实现类型。</summary>
        private static readonly Dictionary<Type, Type[]> implementations = new Dictionary<Type, Type[]>();

        /// <summary>查找指定类型在已加载程序集中的实现。</summary>
        public static Type[] GetImplementationsOf(Type type)
        {
            if (!implementations.TryGetValue(type, out var result))
            {
                loadedAssemblies ??= AppDomain.CurrentDomain.GetAssemblies().Where(assembly => !assembly.IsDynamic).ToArray();
                var found = new List<Type>();
                foreach (var assembly in loadedAssemblies)
                {
                    // 单个不可枚举程序集不阻断其他业务扩展的发现；不额外加载磁盘程序集。
                    try { found.AddRange(assembly.GetExportedTypes().Where(candidate => type.IsAssignableFrom(candidate) && !candidate.IsAbstract)); }
                    catch (Exception error) when (error is ReflectionTypeLoadException or TypeLoadException or System.IO.FileNotFoundException or System.IO.FileLoadException)
                    { UnityEngine.Debug.LogWarning($"无法枚举程序集 {assembly.FullName}：{error}"); }
                }
                result = found.ToArray();
                implementations.Add(type, result);
            }
            return (Type[])result.Clone();
        }
    }
}