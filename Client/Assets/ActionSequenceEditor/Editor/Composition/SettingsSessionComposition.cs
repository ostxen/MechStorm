using ActionSequenceEditor.Application;

namespace ActionSequenceEditor.Composition
{
    /// <summary>仅创建偏好会话；默认实例归宿主私有持有，不提供静态业务读写。</summary>
    public static class SettingsSessionComposition
    {
        /// <summary>创建调用方所需的实例。</summary>
        public static SettingsSession Create() => new SettingsSession(new Infrastructure.SettingsFileStore(
            System.IO.Path.Combine(UnityEngine.Application.dataPath, "../ProjectSettings/WhootActionSequencer.txt")));
    }
}