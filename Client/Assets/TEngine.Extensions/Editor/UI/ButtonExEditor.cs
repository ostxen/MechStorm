using UnityEditor;
using UnityEditor.UI;
using UnityEngine;

namespace TEngine.Extensions.UGUI.Editor
{
    /// <summary>保留原生 Button Inspector，按能力展开扩展参数。</summary>
    [CustomEditor(typeof(ButtonEx), true), CanEditMultipleObjects]
    public sealed class ButtonExEditor : ButtonEditor
    {
        /// <summary>默认折叠低频指针事件。</summary>
        private bool _showPointers;

        /// <summary>多选值不一致时仍允许编辑相关字段，不清空隐藏的监听。</summary>
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            serializedObject.Update();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("点击设置", EditorStyles.boldLabel);
            Field(nameof(ButtonEx.canClick), "允许单击和确认");
            Field(nameof(ButtonEx.clickCooldown), "点击冷却（秒）", "0 表示不限制；单击、双击和导航确认共用。");
            var twice = Field(nameof(ButtonEx.canDoubleClick), "启用双击");
            if (twice.boolValue || twice.hasMultipleDifferentValues)
            {
                Field(nameof(ButtonEx.doubleClickInterval), "双击间隔（秒）", "0 表示立即单击，不等待第二次点击。");
                Field(nameof(ButtonEx.onDoubleClick), "双击");
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("长按设置", EditorStyles.boldLabel);
            var hold = Field(nameof(ButtonEx.canLongPress), "启用长按");
            if (hold.boolValue || hold.hasMultipleDifferentValues)
            {
                Field(nameof(ButtonEx.longPressDuration), "首次触发（秒）");
                var once = Field(nameof(ButtonEx.responseOnceByPress), "仅触发一次");
                if (!once.boolValue || once.hasMultipleDifferentValues)
                    Field(nameof(ButtonEx.longPressInterval), "重复间隔（秒）", "0 表示每帧最多触发一次。");
                Field(nameof(ButtonEx.onPress), "长按");
            }
            EditorGUILayout.Space();
            _showPointers = EditorGUILayout.Foldout(_showPointers, "指针事件", true);
            if (_showPointers)
            {
                Field(nameof(ButtonEx.onPointerDown), "按下");
                Field(nameof(ButtonEx.onPointerUp), "松开");
                Field(nameof(ButtonEx.onPointerEnter), "移入");
                Field(nameof(ButtonEx.onPointerExit), "移出");
            }
            EditorGUILayout.HelpBox("需要拖拽时单独添加 DragHandler；列表中的普通按钮无需添加。", MessageType.Info);
            serializedObject.ApplyModifiedProperties();
        }

        /// <summary>使用原生序列化绘制，支持多选、撤销与预制体覆盖。</summary>
        private SerializedProperty Field(string name, string label, string tooltip = null)
        {
            var field = serializedObject.FindProperty(name);
            EditorGUILayout.PropertyField(field, new GUIContent(label, tooltip), true);
            return field;
        }
    }
}
