using UnityEngine;

namespace ActionSequenceEditor
{
    /// <summary>提供 Unity Inspector 的编辑期选择代理，不进入运行时领域。</summary>
    public class InspectorSelectionTarget : ScriptableObject
    {
        /// <summary>创建属性面板控制器的回调。</summary>
        private System.Func<Presentation.PropertyPresenter> createPresenter;
        /// <summary>代理由所属宿主注入工厂，每个Inspector独立持有输入草稿。</summary>
        public void Bind(System.Func<Presentation.PropertyPresenter> createPresenter)
            => this.createPresenter = createPresenter ?? throw new System.ArgumentNullException(nameof(createPresenter));
        /// <summary>创建与当前目标绑定的属性控制器。</summary>
        public Presentation.PropertyPresenter CreatePresenter() => createPresenter?.Invoke();
    }
}