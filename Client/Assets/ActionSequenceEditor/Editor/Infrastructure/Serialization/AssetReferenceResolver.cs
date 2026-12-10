using System;
using System.IO;
using System.Linq;
using ActionSequenceEditor.Serialization;
using UnityEditor;
using Object = UnityEngine.Object;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>通过GUID及localFileId解析持久资源，不拥有或销毁引用目标。</summary>
    public sealed class AssetReferenceResolver : IAssetReferenceResolver
    {
        /// <summary>取得资源可持久化的引用标识。</summary>
        public AssetReference Identify(Object value, Type declaredType)
        {
            if (value == null || !declaredType.IsInstanceOfType(value) || !EditorUtility.IsPersistent(value)
                || !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(value, out string guid, out long id)
                || !AssetDatabase.GetAssetPath(value).StartsWith("Assets/", StringComparison.Ordinal))
                throw new InvalidDataException("Non-persistent or out-of-project Unity reference.");
            return new AssetReference(guid, id);
        }
        /// <summary>从标识解析对应的对象。</summary>
        public Object Resolve(AssetReference reference, Type declaredType)
        {
            var path = AssetDatabase.GUIDToAssetPath(reference.Guid);
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal)) throw new InvalidDataException("Missing project Unity reference.");
            var result = AssetDatabase.LoadAllAssetsAtPath(path).SingleOrDefault(value => value != null
                && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(value, out string guid, out long id)
                && guid == reference.Guid && id == reference.LocalFileId);
            if (result == null || !declaredType.IsInstanceOfType(result)) throw new InvalidDataException("Missing or incompatible Unity reference.");
            return result;
        }
    }
}
