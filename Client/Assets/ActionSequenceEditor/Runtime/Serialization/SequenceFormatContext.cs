using System;
using System.Collections.Generic;
using System.IO;

namespace ActionSequenceEditor.Serialization
{
    /// <summary>仅解析显式信任且已加载的精确类型身份，不加载外部程序集。</summary>
    public sealed class SequenceFormatContext
    {
        /// <summary>可供用户选择的类型。</summary>
        private readonly Dictionary<string, Type> types;
        /// <summary>由稳定类型标识查找业务类型的映射。</summary>
        private readonly Dictionary<Type, string> identities;
        /// <summary>将 Unity 对象与持久化引用互相转换的服务。</summary>
        public IAssetReferenceResolver References { get; }
        /// <summary>初始化 SequenceFormatContext 所需的状态。</summary>
        public SequenceFormatContext(IEnumerable<Type> trustedTypes, IAssetReferenceResolver references = null)
        {
            References = references;
            types = new Dictionary<string, Type>(StringComparer.Ordinal);
            identities = new Dictionary<Type, string>();
            foreach (var type in trustedTypes ?? throw new ArgumentNullException(nameof(trustedTypes)))
            {
                if (type == null || type.IsAbstract || type.IsInterface || type.ContainsGenericParameters || !type.IsSerializable) continue;
                var id = Identity(type);
                if (types.TryGetValue(id, out var existing) && existing != type) throw new InvalidDataException("Conflicting trusted type: " + id);
                types[id] = type;
                identities[type] = id;
            }
        }
        /// <summary>文档记录完整类型名和程序集名；移动脚本不改变标识，更名则会影响旧文档读回。</summary>
        public static string Identity(Type type) => type.FullName + ", " + type.Assembly.GetName().Name;
        /// <summary>判断类型是否在已知类型集合中。</summary>
        public bool ContainsType(Type type) => type != null && identities.ContainsKey(type);
        /// <summary>根据文档内的标识解析类型。</summary>
        public Type ResolveType(string identity, Type declaration, string path)
        {
            if (identity == null || !types.TryGetValue(identity, out var type) || !declaration.IsAssignableFrom(type))
                throw new InvalidDataException(path + ": unknown or incompatible type identity.");
            return type;
        }
        /// <summary>类型身份在受信任目录建立时计算一次；逐字段捕获不重复读取程序集元数据。</summary>
        internal string RequireIdentity(Type type, string path)
        {
            if (type == null || !identities.TryGetValue(type, out var identity))
                throw new InvalidDataException(path + ": unknown or incompatible type identity.");
            return identity;
        }
        /// <summary>拒绝未登记的类型标识。</summary>
        public void RequireType(Type type, string path) => RequireIdentity(type, path);
    }
}
