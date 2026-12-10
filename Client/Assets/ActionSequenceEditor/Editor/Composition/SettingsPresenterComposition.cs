using ActionSequenceEditor.Application;
using ActionSequenceEditor.Presentation;

namespace ActionSequenceEditor.Composition
{
    /// <summary>两种原生偏好视图共享会话，但各自持有Presenter草稿与订阅。</summary>
    public static class SettingsPresenterComposition
    {
        /// <summary>创建调用方所需的实例。</summary>
        public static SettingsPresenter Create(ISettingsView view, SettingsSession session) => new SettingsPresenter(session, view);
    }
}
