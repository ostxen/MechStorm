using TEngine.Extensions.PlayableAnimation;
using UnityEditor;
using UnityEngine;

namespace TEngine.Extensions.Editor.Animation
{
    /// <summary>内联配置与库条目使用同一校验和隔离预览。</summary>
    [CustomPropertyDrawer(typeof(AnimationClipConfig))]
    public sealed class AnimationClipConfigDrawer : PropertyDrawer
    {
        private static float Row => EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) => property.isExpanded
            ? Row * 5 + EditorGUI.GetPropertyHeight(property.FindPropertyRelative("_defaults"), true) : Row;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            using var scope = new EditorGUI.PropertyScope(position, label, property);
            position.height = EditorGUIUtility.singleLineHeight;
            property.isExpanded = EditorGUI.Foldout(position, property.isExpanded, scope.content, true);
            if (!property.isExpanded) return;
            using var indent = new EditorGUI.IndentLevelScope();
            position.y += Row;
            EditorGUI.PropertyField(position, property.FindPropertyRelative("_animationId"));
            position.y += Row;
            EditorGUI.PropertyField(position, property.FindPropertyRelative("_clip"));
            position.y += Row;
            var defaults = property.FindPropertyRelative("_defaults");
            position.height = EditorGUI.GetPropertyHeight(defaults, true);
            EditorGUI.PropertyField(position, defaults, true);
            if (property.hasMultipleDifferentValues) return;
            position.y += position.height + EditorGUIUtility.standardVerticalSpacing;
            position.height = Row * 2 - EditorGUIUtility.standardVerticalSpacing;
            var transition = (AnimationClipConfig)property.boxedValue;
            var error = property.serializedObject.targetObject is AnimationClipLibrary
                ? transition.BindingError() : transition.ValidationError();
            if (error != null) EditorGUI.HelpBox(EditorGUI.IndentedRect(position), error, MessageType.Warning);
            else if (GUI.Button(EditorGUI.IndentedRect(position), "预览此过渡")) ClipPreviewWindow.OpenTransition(transition);
        }
    }
}
