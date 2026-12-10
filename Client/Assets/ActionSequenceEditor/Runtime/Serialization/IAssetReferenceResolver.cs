using System;
using Object = UnityEngine.Object;

namespace ActionSequenceEditor.Serialization
{
    /// <summary>将借入的Unity资源与持久身份互换，不承担资源所有权。</summary>
    public interface IAssetReferenceResolver
    {
        /// <summary>取得资源可持久化的引用标识。</summary>
        AssetReference Identify(Object value, Type declaredType);
        /// <summary>从标识解析对应的对象。</summary>
        Object Resolve(AssetReference reference, Type declaredType);
    }

    /// <summary>用GUID与文件内标识区分主资源和子资源。</summary>
    public readonly struct AssetReference
    {
        /// <summary>资源文件的 Unity GUID。</summary>
        public string Guid { get; }
        /// <summary>区分同一资源文件内对象的本地标识。</summary>
        public long LocalFileId { get; }
        /// <summary>用资源文件的 Unity GUID和区分同一资源文件内对象的本地标识初始化 AssetReference。</summary>
        public AssetReference(string guid, long localFileId) { Guid = guid; LocalFileId = localFileId; }
    }
}
