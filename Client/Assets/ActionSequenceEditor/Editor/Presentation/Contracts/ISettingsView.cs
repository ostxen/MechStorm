using ActionSequenceEditor.Application;

namespace ActionSequenceEditor.Presentation
{
    /// <summary>只接收偏好快照及当前操作错误，不暴露可写会话。</summary>
    public interface ISettingsView
    {
        /// <summary>用当前状态刷新视图。</summary>
        void Render(EditorSettings state);
        /// <summary>向用户显示操作失败原因。</summary>
        void ShowError(string message);
    }
}
