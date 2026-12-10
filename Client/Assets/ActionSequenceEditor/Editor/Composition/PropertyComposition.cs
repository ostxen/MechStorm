using ActionSequenceEditor.Presentation;
using ActionSequenceEditor.Application;

namespace ActionSequenceEditor.Composition
{
    /// <summary>属性控件由宿主显式取得共享编辑用例，Presenter本身不查找全局状态。</summary>
    public static class PropertyComposition
    {
        /// <summary>创建调用方所需的实例。</summary>
        public static PropertyPresenter Create(PropertyEditing properties, NodeEditing nodes, ClipEditing clips, SelectionState selection, SettingsSession settings)
        {
            if (settings == null) throw new System.ArgumentNullException(nameof(settings));
            return new PropertyPresenter(properties, nodes, clips, () => settings.Current, selection);
        }
    }
}
