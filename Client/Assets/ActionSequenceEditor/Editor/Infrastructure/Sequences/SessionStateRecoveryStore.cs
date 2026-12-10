using ActionSequenceEditor.Application;
using UnityEditor;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>SessionState 只保存本工具的恢复键，不写作者文件。</summary>
    public sealed class SessionStateRecoveryStore : IRecoveryStore
    {
        /// <summary>用于标识当前条目或存储位置的键。</summary>
        private const string Key = "ActionSequenceEditor.JsonRecovery";
        /// <summary>读取当前内容。</summary>
        public string Read() => SessionState.GetString(Key, "");
        /// <summary>写入指定内容。</summary>
        public void Write(string snapshot) => SessionState.SetString(Key, snapshot);
    }
}
