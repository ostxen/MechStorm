using System.IO;
using UnityEditor;
using UnityEngine;

namespace TEngine.Extensions.Editor.Animation
{
    /// <summary>手动生成，项目可提供预填配置，不监听资源导入。</summary>
    public sealed class AnimationIdGeneratorWindow : EditorWindow
    {
        [SerializeField] private AnimationIdGenerator _settings = new();
        private Vector2 _scroll;
        private string _message;
        private MessageType _type;

        [MenuItem("TEngine/Animation/Generate Animation IDs")]
        private static void Open() => ShowSettings(null);

        public static void ShowSettings(AnimationIdGenerator preset)
        {
            var window = GetWindow<AnimationIdGeneratorWindow>("Animation IDs");
            if (preset == null) return;
            window._settings = preset;
            window._message = null;
            window.Repaint();
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Folder 填 Assets 下的目录，或留空只使用 Libraries。两者合并去重。ID 格式：Group.Action。", MessageType.Info);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            using (var serialized = new SerializedObject(this))
            {
                var settings = serialized.FindProperty(nameof(_settings));
                settings.isExpanded = true;
                EditorGUILayout.PropertyField(settings, new GUIContent("生成参数"), true);
                if (serialized.ApplyModifiedProperties()) _message = null;
            }
            EditorGUILayout.EndScrollView();
            if (_message != null) EditorGUILayout.HelpBox(_message, _type);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Validate")) Run(true);
                if (GUILayout.Button("Generate")) Run(false);
            }
        }

        /// <summary>配置错误在参数旁显示，文件写入与导入异常直接上报。</summary>
        private void Run(bool validateOnly)
        {
            try
            {
                bool changed = _settings.Generate(validateOnly);
                _type = changed && validateOnly ? MessageType.Warning : MessageType.Info;
                _message = !changed ? "生成文件与所选库一致。" : validateOnly ? "校验通过，需生成或更新文件。" : "已生成 " + _settings.OutputPath;
            }
            catch (InvalidDataException error)
            {
                _message = error.Message;
                _type = MessageType.Error;
            }
        }
    }
}
