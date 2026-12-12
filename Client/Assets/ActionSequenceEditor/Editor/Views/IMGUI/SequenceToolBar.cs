using UnityEngine;
using UnityEditor;
using ActionSequenceEditor.Composition;

namespace ActionSequenceEditor.Views.IMGUI
{
    /// <summary>文档工具栏只展示逐窗绑定，并将按钮意图交给对应Presenter。</summary>
    public sealed class SequenceToolBar
    {
        /// <summary>将窗口与共享会话连接的绑定。</summary>
        private readonly WindowBinding binding;
        /// <summary>用将窗口与共享会话连接的绑定初始化 SequenceToolBar。</summary>
        public SequenceToolBar(WindowBinding binding) { this.binding = binding; }
        /// <summary>绘制当前 IMGUI 界面并处理输入。</summary>
        public void OnGUI(float width = 600)
        {
            GUILayout.BeginHorizontal(EditorStyles.toolbar);

            DrawSourcePicker(width);
            DrawToolBarExtension();
            GUILayout.FlexibleSpace();

            DrawToolBarRight(width);

            GUILayout.EndHorizontal();
        }

        /// <summary>绘制目标序列的自定义工具栏。</summary>
        private void DrawToolBarExtension()
        {
            if (!binding.Sequence.HasSequence) return;
            var toolBarExtension = CustomViewFactory.CreateIMGUIToolBar(binding.Sequence.SequenceType);
            if (toolBarExtension == null) return;
            GUILayout.Space(5);
            var line = GUILayoutUtility.GetRect(1, 18, GUILayout.Width(1));
            EditorGUI.DrawRect(new Rect(line.x, line.y + 3, 1, 13), new Color(0, 0, 0, .45f));
            GUILayout.Space(5);
            toolBarExtension.OnGUI(binding.Extensions);
        }

        /// <summary>绘制切换来源文档的控件。</summary>
        private void DrawSourcePicker(float available)
        {
            var content = new GUIContent(binding.DocumentLabel, EditorGUIUtility.IconContent("TextAsset Icon").image, binding.DocumentTooltip);
            var style = EditorStyles.toolbarDropDown;
            var mark = binding.DocumentDirty ? " *" : "";
            var width = Mathf.Clamp(style.CalcSize(content).x + 24, 200, 320);
            width = Mathf.Min(width, Mathf.Max(54, available - (available >= 680 ? 350 : 184)));
            var name = content.text;
            content.text = name + mark;
            while (name.Length > 0 && style.CalcSize(content).x + 6 > width)
            {
                name = name.Substring(0, name.Length - 1);
                content.text = name + "…" + mark;
            }
            if (GUILayout.Button(content, style, GUILayout.Width(width)))
            {
                EditorApplication.delayCall += () =>
                {
                    binding.Sequence.Invoke(Presentation.SequenceIntent.Open);
                };
            }
        }


        /// <summary>绘制工具栏右侧的操作入口。</summary>
        private void DrawToolBarRight(float width)
        {
            var color = GUI.color;
            try
            {
                GUI.color = Color.white.WithAlpha(0.3f);
                if (width >= 680) GUILayout.Label(string.Format(EditorText.ToolBarLastSaveTime, binding.LastSave.ToString("HH:mm:ss")), EditorStyles.miniLabel);
            }
            finally { GUI.color = color; }

            if (GUILayout.Button(new GUIContent(Styles.SaveIcon, EditorText.SaveMenuHint), EditorStyles.toolbarButton,
                    GUILayout.Width(26)))
            {
                EditorApplication.delayCall += () => binding.Sequence.Invoke(Presentation.SequenceIntent.Save);
            }
            if (Event.current.type == EventType.ContextClick && GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition))
            {
                var menu = new GenericMenu();
                binding.PopulateSaveMenu((label, action) => menu.AddItem(new GUIContent(label), false, () => action()));
                menu.ShowAsContext(); Event.current.Use();
            }

            EditorGUI.BeginChangeCheck();
            var magnet = GUILayout.Toggle(binding.CurrentSettings.MagnetSnapping,
                new GUIContent(Styles.MagnetIcon, EditorText.OpenMagnetSnappingTips),
                EditorStyles.toolbarButton);
            if (EditorGUI.EndChangeCheck()) binding.Settings.Change(magnetSnapping: magnet);
            if (!string.IsNullOrEmpty(binding.SettingsError)) GUILayout.Label(new GUIContent("!", binding.SettingsError), EditorStyles.miniLabel);

            if (GUILayout.Button(new GUIContent(Styles.SettingsIcon, EditorText.OpenSettingsTooltip),
                    EditorStyles.toolbarButton, GUILayout.Width(26)))
            {
                SettingsWindow.Show(new Rect(Styles.ScreenWidth - 5 - 400 - Styles.TimelineLeftTotalWidth, 25, 400,
                    Styles.ScreenHeight - 70), binding.CreateSettings);
            }
        }
    }
}