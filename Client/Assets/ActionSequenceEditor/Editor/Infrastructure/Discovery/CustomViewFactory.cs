using System;
using System.Collections.Generic;
using System.Linq;
using ActionSequenceEditor.Infrastructure;
using ActionSequenceEditor.Views.IMGUI;

namespace ActionSequenceEditor
{
    /// <summary>解析业务扩展绑定并按原生技术创建视图实例。</summary>
    public static class CustomViewFactory
    {
        /// <summary>可用于 IMGUI 工具栏和属性面板的候选类型。</summary>
        private static Type[] imguiToolBarTypes, inspectorTypes;
        /// <summary>按目标类型缓存的 IMGUI 工具栏绑定。</summary>
        private static readonly Dictionary<Type, Type> imguiToolBarBindings = new Dictionary<Type, Type>();
        /// <summary>按目标类型缓存的属性面板绑定。</summary>
        private static readonly Dictionary<Type, Type> inspectorBindings = new Dictionary<Type, Type>();
        /// <summary>发现符合条件的视图实现。</summary>
        private static Type[] Discover(Type type) => ActionSequenceEditorTypeCatalog.DerivedFrom(type).Select(i => i.type).ToArray();

        /// <summary>为目标类型创建 IMGUI 工具栏。</summary>
        public static IMGUIToolBar CreateIMGUIToolBar(Type sequenceType)
        {
            if (sequenceType == null) return null;
            imguiToolBarTypes ??= Discover(typeof(IMGUIToolBar));
            if (!imguiToolBarBindings.TryGetValue(sequenceType, out var type))
                imguiToolBarBindings[sequenceType] = type = ExtensionResolver.ResolveExtension(imguiToolBarTypes, sequenceType, false);
            return type == null ? null : (IMGUIToolBar)Activator.CreateInstance(type);
        }
        /// <summary>为目标类型创建 IMGUI 属性面板。</summary>
        public static PropertyInspector CreateIMGUIInspector(Type targetType)
        {
            var type = ResolveInspectorType(targetType);
            return type == null ? null : (PropertyInspector)Activator.CreateInstance(type);
        }

        /// <summary>解析目标类型对应的属性面板类型。</summary>
        public static Type ResolveInspectorType(Type targetType)
        {
            inspectorTypes ??= Discover(typeof(PropertyInspector)).Where(t => t.IsDefined(typeof(IMGUIInspectorForAttribute), true)).ToArray();
            if (!inspectorBindings.TryGetValue(targetType, out var type))
                inspectorBindings[targetType] = type = ExtensionResolver.ResolveExtension(inspectorTypes, targetType, true);
            return type;
        }

        /// <summary>为目标类型创建 UI Toolkit 工具栏。</summary>
        public static UIToolKitBar CreateToolKitBar(Type sequenceType)
        {
            var type = sequenceType == null ? null : ExtensionResolver.ResolveExtension(Discover(typeof(UIToolKitBar)), sequenceType, typeof(ToolKitBarForAttribute));
            return type == null ? null : (UIToolKitBar)Activator.CreateInstance(type);
        }
        /// <summary>为目标类型创建 UI Toolkit 字段绘制器。</summary>
        public static UIToolkitPropertyDrawer CreateToolkitPropertyDrawer(Type targetType)
        {
            var type = ExtensionResolver.ResolveExtension(Discover(typeof(UIToolkitPropertyDrawer)), targetType, typeof(ToolkitPropertyDrawerForAttribute));
            return type == null ? null : (UIToolkitPropertyDrawer)Activator.CreateInstance(type);
        }

    }
}