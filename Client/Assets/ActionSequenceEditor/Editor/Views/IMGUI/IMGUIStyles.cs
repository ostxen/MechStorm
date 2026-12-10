using UnityEngine;

namespace ActionSequenceEditor.Views.IMGUI
{
    /// <summary>集中提供 IMGUI 使用的样式。</summary>
    internal static class IMGUIStyles
    {
        /// <summary>面板标题样式。</summary>
        private static GUIStyle header;
        /// <summary>属性标题框使用的样式。</summary>
        public static GUIStyle HeaderBoxStyle => header ??= ((GUISkin)Resources.Load("ActionSequenceEditor/StyleSheet")).GetStyle("HeaderBox");
    }
}
