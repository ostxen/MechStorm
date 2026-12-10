using System;
using System.Collections.Generic;

namespace ActionSequenceEditor.Application
{
    /// <summary>隔离偏好的持久化载体。</summary>
    public interface IPreferencesStore
    {
        /// <summary>读取当前内容。</summary>
        EditorSettings Read();
        /// <summary>写入指定内容。</summary>
        void Write(EditorSettings settings);
    }

    /// <summary>共享偏好提交结果，不把存储异常变成成功通知。</summary>
    public readonly struct SettingsResult
    {
        /// <summary>操作是否成功完成。</summary>
        public bool Succeeded { get; }
        /// <summary>状态变化时通知订阅方。</summary>
        public bool Changed { get; }
        /// <summary>本次操作的错误说明。</summary>
        public string Error { get; }
        /// <summary>将片段时序问题转换为当前语言的说明。</summary>
        public string Warning { get; }
        /// <summary>用操作是否成功完成和状态变化时通知订阅方初始化 SettingsResult。</summary>
        private SettingsResult(bool succeeded, bool changed, string error, string warning)
        { Succeeded = succeeded; Changed = changed; Error = error; Warning = warning; }
        /// <summary>构建成功结果。</summary>
        public static SettingsResult Success(bool changed, string warning = null) => new SettingsResult(true, changed, null, warning);
        /// <summary>保留失败原因并返回操作结果。</summary>
        public static SettingsResult Failure(string error) => new SettingsResult(false, false, error, null);
    }

    /// <summary>负责共享偏好提交和成功后的变更通知。</summary>
    public sealed class SettingsSession
    {
        /// <summary>保存用户设置的存储。</summary>
        private readonly IPreferencesStore store;
        /// <summary>是否正在提交设置。</summary>
        private bool committing;
        /// <summary>目前生效的值。</summary>
        public EditorSettings Current { get; private set; }
        /// <summary>状态变化时通知订阅方。</summary>
        public event Action Changed;

        /// <summary>用保存用户设置的存储初始化 SettingsSession。</summary>
        public SettingsSession(IPreferencesStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            Current = store.Read() ?? throw new InvalidOperationException("偏好存储返回空值。");
        }

        /// <summary>持久化成功才发布状态，失败保留原值。</summary>
        public SettingsResult Commit(EditorSettings candidate)
        {
            if (candidate == null) throw new ArgumentNullException(nameof(candidate));
            if (committing) return SettingsResult.Failure("偏好正在提交。");
            if (Current.Equals(candidate)) return SettingsResult.Success(false);
            committing = true;
            try
            {
                try { store.Write(candidate); }
                catch (Exception error) { return SettingsResult.Failure(error.Message); }
                Current = candidate;
                // 显示订阅失败不能把已落盘的提交变成失败，也不能阻断其他视图。
                var errors = new List<string>();
                foreach (var listener in Changed?.GetInvocationList() ?? Array.Empty<Delegate>())
                {
                    try { ((Action)listener)(); }
                    catch (Exception error) { errors.Add(error.Message); }
                }
                return SettingsResult.Success(true, errors.Count == 0 ? null : string.Join("; ", errors));
            }
            finally { committing = false; }
        }
    }
}
