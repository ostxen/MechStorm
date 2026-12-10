using System;

namespace ActionSequenceEditor
{
    /// <summary>编辑器扩展绑定明确目标类型与子类策略，不进入Runtime业务声明。</summary>
    public abstract class EditorViewBindingAttribute : Attribute
    {
        /// <summary>此视图要绑定的目标类型。</summary>
        public Type Target { get; }
        /// <summary>是否将此绑定也应用于目标类型的派生类。</summary>
        public bool Children { get; }
        /// <summary>指定绑定的目标类型，以及该绑定是否适用于派生类。</summary>
        protected EditorViewBindingAttribute(Type target, bool children) { Target = target; Children = children; }
    }
    /// <summary>IMGUI属性绘制的显式绑定。</summary>
    public sealed class IMGUIInspectorForAttribute : EditorViewBindingAttribute
    {
        /// <summary>指定绑定的目标类型，以及该绑定是否适用于派生类。</summary>
        public IMGUIInspectorForAttribute(Type target, bool children = false) : base(target, children)
        {
            
        } 
    }
    /// <summary>IMGUI工具栏绘制的显式绑定。</summary>
    public sealed class IMGUIToolBarForAttribute : EditorViewBindingAttribute
    {
        /// <summary>指定绑定的目标类型，以及该绑定是否适用于派生类。</summary>
        public IMGUIToolBarForAttribute(Type target, bool children = false) : base(target, children)
        {
            
        }
    }
    /// <summary>Toolkit工具栏构建的独立绑定。</summary>
    public sealed class ToolKitBarForAttribute : EditorViewBindingAttribute
    {
        /// <summary>指定绑定的目标类型，以及该绑定是否适用于派生类。</summary>
        public ToolKitBarForAttribute(Type target, bool children = false) : base(target, children)
        {
            
        }
    }
    /// <summary>Toolkit属性控件构建的独立绑定。</summary>
    public sealed class ToolkitPropertyDrawerForAttribute : EditorViewBindingAttribute
    {
        /// <summary>指定绑定的目标类型，以及该绑定是否适用于派生类。</summary>
        public ToolkitPropertyDrawerForAttribute(Type target, bool children = false) : base(target, children)
        {
            
        } 
    }

}
