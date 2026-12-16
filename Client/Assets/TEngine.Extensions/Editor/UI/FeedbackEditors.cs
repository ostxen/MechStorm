using System.Collections.Generic;
using TEngine.Extensions.UGUI.Feedback;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.UI;

namespace TEngine.Extensions.UGUI.Editor
{
    /// <summary>误挂在图标上会改变 UGUI 选中的处理对象；这里只提示，不自动重排组件。</summary>
    [CustomEditor(typeof(PressScaleFeedback)), CanEditMultipleObjects]
    internal sealed class PressScaleFeedbackEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            foreach (PressScaleFeedback effect in targets)
            {
                if (!FeedbackPlacement.UnderButton(effect)) continue;
                EditorGUILayout.HelpBox("当前子节点可能截获父按钮的按下事件。请把组件移到按钮根节点，Target 指向要缩放的子节点。", MessageType.Warning);
                break;
            }
        }
    }

    [CustomEditor(typeof(ClickSoundFeedback)), CanEditMultipleObjects]
    internal sealed class ClickSoundFeedbackEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            foreach (ClickSoundFeedback effect in targets)
            {
                if (effect.TryGetComponent<ButtonEx>(out _))
                    EditorGUILayout.HelpBox("ButtonEx 已自行发送点击音效，无需重复挂载。", MessageType.Info);
                else if (FeedbackPlacement.UnderButton(effect))
                    EditorGUILayout.HelpBox("子节点可能截获父按钮的点击。请把音效组件移到按钮根节点。", MessageType.Warning);
                else continue;
                break;
            }
        }
    }

    internal static class FeedbackPlacement
    {
        internal static bool UnderButton(Component effect) => !effect.TryGetComponent<Selectable>(out _) && effect.GetComponentInParent<Button>(true);
    }

    /// <summary>两种资源共用列表和诊断，保持运行时的首条有效规则优先顺序。</summary>
    [CustomEditor(typeof(UIAudioProfile)), CanEditMultipleObjects]
    internal class UIAudioProfileEditor : UnityEditor.Editor
    {
        private ReorderableList _list;
        private SerializedProperty _rules;
        private readonly Dictionary<int, int> _covered = new();

        protected virtual void OnEnable()
        {
            _rules = serializedObject.FindProperty("rules");
            _list = new ReorderableList(serializedObject, _rules, true, true, true, true)
            {
                drawHeaderCallback = rect => EditorGUI.LabelField(rect, "音效规则（首条有效匹配优先）"),
                elementHeight = 3 * (EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing) + 4,
                drawElementCallback = DrawRule,
                onAddCallback = AddRule
            };
        }

        /// <summary>Unity 数组扩容会复制最后一项，显式初始化以免复制旧音效或掩码。</summary>
        private void AddRule(ReorderableList list)
        {
            int index = _rules.arraySize++;
            var rule = _rules.GetArrayElementAtIndex(index);
            rule.FindPropertyRelative("cue").intValue = (int)UIAudioCue.Click;
            rule.FindPropertyRelative("devices").intValue = (int)UIAudioDevice.All;
            rule.FindPropertyRelative("clip").objectReferenceValue = null;
            list.index = index;
        }

        private void DrawRule(Rect rect, int index, bool active, bool focused)
        {
            var rule = _rules.GetArrayElementAtIndex(index);
            rect.y += 2;
            rect.height = EditorGUIUtility.singleLineHeight;
            EditorGUI.PropertyField(rect, rule.FindPropertyRelative("cue"), new GUIContent("事件"));
            rect.y += rect.height + EditorGUIUtility.standardVerticalSpacing;
            EditorGUI.PropertyField(rect, rule.FindPropertyRelative("devices"), new GUIContent("设备"));
            rect.y += rect.height + EditorGUIUtility.standardVerticalSpacing;
            EditorGUI.PropertyField(rect, rule.FindPropertyRelative("clip"), new GUIContent("音效"));
        }

        protected virtual bool ShowRules() => true;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            if (ShowRules())
            {
                // 长度不同的多选数组扩容可能覆盖较长数组，禁止批量结构编辑。
                bool multiple = targets.Length > 1;
                _list.displayAdd = _list.displayRemove = _list.draggable = !multiple;
                _list.DoLayoutList();
                if (multiple) EditorGUILayout.HelpBox("多选仅编辑共有项；请单选以调整顺序、增删或检查遮挡。", MessageType.Info);
                else DrawWarnings();
            }
            serializedObject.ApplyModifiedProperties();
        }

        private void DrawWarnings()
        {
            _covered.Clear();
            for (int i = 0; i < _rules.arraySize; i++)
            {
                var rule = _rules.GetArrayElementAtIndex(i);
                int cue = rule.FindPropertyRelative("cue").intValue;
                int devices = rule.FindPropertyRelative("devices").intValue & (int)UIAudioDevice.All;
                if (devices == 0)
                {
                    EditorGUILayout.HelpBox($"第 {i + 1} 条未选择设备，无法匹配。", MessageType.Warning);
                    continue;
                }
                if (!rule.FindPropertyRelative("clip").objectReferenceValue) continue;
                _covered.TryGetValue(cue, out int previous);
                if ((previous & devices) == devices)
                    EditorGUILayout.HelpBox($"第 {i + 1} 条已被前面同事件的有效规则完全覆盖，请调整顺序。", MessageType.Warning);
                _covered[cue] = previous | devices;
            }
        }
    }

    [CustomEditor(typeof(UIAudioOverride)), CanEditMultipleObjects]
    internal sealed class UIAudioOverrideEditor : UIAudioProfileEditor
    {
        protected override bool ShowRules()
        {
            var mode = serializedObject.FindProperty("mode");
            EditorGUILayout.PropertyField(mode, new GUIContent("覆盖模式"));
            if (mode.hasMultipleDifferentValues) return true;
            var value = (UIAudioOverrideMode)mode.intValue;
            string hint = value switch
            {
                UIAudioOverrideMode.Silent => "当前控件静音，原有规则保留。",
                UIAudioOverrideMode.Exclusive => "仅使用局部规则，未命中时不播放。",
                _ => "未命中局部规则时使用全局配置。"
            };
            EditorGUILayout.HelpBox(hint, MessageType.Info);
            return value != UIAudioOverrideMode.Silent;
        }
    }
}
