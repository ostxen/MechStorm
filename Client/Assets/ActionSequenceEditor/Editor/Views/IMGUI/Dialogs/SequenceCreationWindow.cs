using ActionSequenceEditor.Model;
using System;
using System.Linq;
using ActionSequenceEditor.Presentation;
using UnityEditor;
using UnityEngine;

namespace ActionSequenceEditor.Views.IMGUI
{
    /// <summary>创建弹窗只收集原生控件输入，目录和提交由显式文档绑定提供。</summary>
    public class SequenceCreationWindow : PopupWindowContent
    {
        /// <summary>决定窗口初始大小和位置的矩形。</summary>
        private static Rect _myRect;
        /// <summary>可供用户选择的类型。</summary>
        private Type[] types = Array.Empty<Type>();
        /// <summary>当前选中的类型下标。</summary>
        private int selectedTypeIndex;
        /// <summary>用户输入的资源名。</summary>
        private string requestedName = "NewAction";
        /// <summary>最近一次操作失败的原因。</summary>
        private string error;
        /// <summary>提供可选类型或格式的目录。</summary>
        private ISequenceDialogCatalog catalog;
        /// <summary>按用户选择创建文档的回调。</summary>
        private Func<Type, string, bool> tryCreate;

        /// <summary>打开窗口并显示当前内容。</summary>
        public static void Show(ISequenceDialogCatalog catalog, Func<Type, string, bool> tryCreate)
        {
            var rect = new Rect(20, 25, 360, 150);
            _myRect = rect;
            PopupWindow.Show(new Rect(rect.x, rect.y, 0, 0), new SequenceCreationWindow
            { catalog = catalog ?? throw new ArgumentNullException(nameof(catalog)), tryCreate = tryCreate ?? throw new ArgumentNullException(nameof(tryCreate)) });
        }

        /// <summary>计算弹窗所需的尺寸。</summary>
        public override Vector2 GetWindowSize()
        {
            return new Vector2(_myRect.width, _myRect.height);
        }

        /// <summary>窗口打开时初始化界面。</summary>
        public override void OnOpen()
        {
            types = catalog.CreationTypes();
            editorWindow.titleContent = new GUIContent(EditorText.CreateSequence);
        }

        /// <summary>绘制当前 IMGUI 界面并处理输入。</summary>
        public override void OnGUI(Rect rect)
        {
            EditorGUILayout.LabelField(EditorText.CreateSequence, EditorStyles.boldLabel);
            if (types.Length == 0)
            {
                EditorGUILayout.HelpBox(EditorText.NoResourceTypes, MessageType.Warning);
                return;
            }
            if (types.Length > 1) selectedTypeIndex = EditorGUILayout.Popup(new GUIContent(EditorText.CreationTypeLabel), selectedTypeIndex,
                types.Select(t => new GUIContent(types.Count(other => TypeName(other) == TypeName(t)) > 1
                    ? TypeName(t) + " (" + t.FullName + ")" : TypeName(t), t.FullName)).ToArray());
            requestedName = EditorGUILayout.TextField(EditorText.CreationNameLabel, requestedName);
            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
            if (GUILayout.Button(EditorText.CreateAssetConfirm))
            {
                try { SubmitCreation(); }
                catch (Exception exception) when (exception is ArgumentException or System.IO.IOException or System.IO.InvalidDataException or UnauthorizedAccessException)
                { error = exception.Message; }
            }
            if (GUILayout.Button(EditorText.TipsCancel)) editorWindow.Close();
        }

        /// <summary>校验输入并提交创建请求。</summary>
        void SubmitCreation()
        {
            if (types.Length == 0) throw new InvalidOperationException(EditorText.NoResourceTypes);
            var type = types[selectedTypeIndex];
            if (SequenceCreationPrompt.Submit(catalog, type, requestedName, tryCreate)) editorWindow?.Close();
        }

        /// <summary>供用户识别的类型名。</summary>
        public static string TypeName(Type type) => SequenceCreationPrompt.TypeName(type);
    }
}