using System;
using ActionSequenceEditor.Presentation;
using UnityEngine.UIElements;

namespace ActionSequenceEditor
{
    /// <summary>业务属性扩展只获得所属属性Presenter及显式目标。</summary>
    public abstract class UIToolkitPropertyDrawer
    {
        /// <summary>向给定容器填充界面元素。</summary>
        public abstract void Populate(VisualElement root, PropertyTargetState target, PropertyPresenter presenter, Action refresh); 
    }
}
