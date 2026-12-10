using System;
using System.Collections.Generic;
using System.Linq;
using ActionSequenceEditor.Serialization;
using UnityEditor.Compilation;
using Object = UnityEngine.Object;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>装配唯一格式目录与生产受信任类型上下文。</summary>
    public static class SequenceFormats
    {
        /// <summary>项目使用的序列格式注册表。</summary>
        public static SequenceFormatRegistry Registry { get; } = new SequenceFormatRegistry(new ISequenceFormat[] { new SequenceJsonFormat() });
        /// <summary>项目环境使用的格式上下文。</summary>
        private static SequenceFormatContext production;
        /// <summary>可用于序列化的类型和资源解析规则。</summary>
        public static SequenceFormatContext Context => production ??= CreateContext();
        /// <summary>只发现已加载的生产类型；测试类型必须由隔离调用显式提供。</summary>
        public static SequenceFormatContext CreateContext(params Type[] explicitTestTypes)
        {
            var editorOnly = new HashSet<string>(CompilationPipeline.GetAssemblies(AssembliesType.Editor)
                .Where(a => (a.flags & AssemblyFlags.EditorAssembly) != 0).Select(a => a.name), StringComparer.Ordinal);
            var trusted = new List<Type>();
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var name = assembly.GetName().Name;
                if (assembly.IsDynamic || editorOnly.Contains(name) || name.EndsWith(".Tests", StringComparison.Ordinal)
                    || name.IndexOf(".Verification", StringComparison.Ordinal) >= 0 || name.EndsWith(".Editor", StringComparison.Ordinal)
                    || name.StartsWith("UnityEditor", StringComparison.Ordinal)) continue;
                Type[] types;
                try { types = assembly.GetTypes(); }
                catch (System.Reflection.ReflectionTypeLoadException error) { types = error.Types.Where(t => t != null).ToArray(); }
                trusted.AddRange(types.Where(t => t.IsSerializable && !t.IsAbstract && !t.ContainsGenericParameters
                    && t.Namespace != null && !t.Namespace.StartsWith("System", StringComparison.Ordinal)
                    && !t.Namespace.StartsWith("Unity", StringComparison.Ordinal) && !typeof(Object).IsAssignableFrom(t)));
            }
            return new SequenceFormatContext(trusted.Concat(explicitTestTypes), new AssetReferenceResolver());
        }
    }

}
