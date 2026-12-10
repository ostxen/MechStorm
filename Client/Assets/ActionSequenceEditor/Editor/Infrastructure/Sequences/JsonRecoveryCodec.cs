using ActionSequenceEditor.Application;
using UnityEngine;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>恢复封套单独验证版本，作者内容仍由快照端口解析。</summary>
    public sealed class JsonRecoveryCodec : IRecoveryCodec
    {
        /// <summary>将内容编码为可保存的表示。</summary>
        public string Encode(SequenceRecovery recovery) => JsonUtility.ToJson(recovery);
        /// <summary>从持久化表示还原内容。</summary>
        public SequenceRecovery Decode(string text) => JsonUtility.FromJson<SequenceRecovery>(text);
    }
}
