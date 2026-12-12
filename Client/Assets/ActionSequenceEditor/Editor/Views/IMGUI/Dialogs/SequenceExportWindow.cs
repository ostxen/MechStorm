using System;
using ActionSequenceEditor.Presentation;
using UnityEditor;
using UnityEngine;

namespace ActionSequenceEditor
{
    /// <summary>导出窗口保留显式文档绑定，不在点击时重新取得全局会话。</summary>
    public sealed class SequenceExportWindow : EditorWindow
    {
        /// <summary>当前选中的导出格式下标。</summary>
        private int selectedFormatIndex;
        /// <summary>最近一次操作失败的原因。</summary>
        private string error;
        /// <summary>提供可选类型或格式的目录。</summary>
        private ISequenceDialogCatalog catalog;
        /// <summary>取得当前文档的显示名称。</summary>
        private Func<string> getSourceName;
        /// <summary>执行导出请求的回调。</summary>
        private Func<string, string, bool> tryExport;
        /// <summary>为指定目标打开窗口。</summary>
        public static void ShowFor(ISequenceDialogCatalog catalog, Func<string> getSourceName, Func<string, string, bool> tryExport)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            var window = CreateInstance<SequenceExportWindow>();
            window.catalog = catalog;
            window.getSourceName = getSourceName ?? throw new ArgumentNullException(nameof(getSourceName));
            window.tryExport = tryExport ?? throw new ArgumentNullException(nameof(tryExport));
            window.titleContent = new GUIContent(EditorText.Export); window.minSize = new Vector2(360, 130); window.ShowUtility();
        }
        /// <summary>绘制当前 IMGUI 界面并处理输入。</summary>
        private void OnGUI()
        {
            if (tryExport == null) { EditorGUILayout.HelpBox(EditorText.NoSelection, MessageType.Info); return; }
            var formatIds = catalog.ExportIds();
            EditorGUILayout.LabelField(EditorText.Export, EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(EditorText.ExportHint, MessageType.Info);
            if (formatIds.Length == 0) { EditorGUILayout.HelpBox(EditorText.NoExportFormats, MessageType.Warning); return; }
            selectedFormatIndex = EditorGUILayout.Popup(EditorText.FileFormat, Mathf.Clamp(selectedFormatIndex, 0, formatIds.Length - 1), catalog.ExportLabels());
            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
            if (GUILayout.Button(EditorText.Export))
            {
                try
                {
                    var formatId = formatIds[selectedFormatIndex];
                    var targetPath = EditorUtility.SaveFilePanelInProject(EditorText.Export, getSourceName() + "-Export", catalog.ExportExtension(formatId), EditorText.NewPathHint, catalog.DefaultSaveDirectory);
                    if (ExportTo(formatId, targetPath)) Close();
                }
                catch (Exception exception) when (exception is ArgumentException or System.IO.IOException or System.IO.InvalidDataException or UnauthorizedAccessException)
                { error = exception.Message; }
            }
        }
        /// <summary>向指定路径导出副本。</summary>
        public bool ExportTo(string formatId, string targetPath)
        {
            return tryExport(targetPath, formatId);
        }
    }
}
