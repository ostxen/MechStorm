using System;
using System.Linq;
using ActionSequenceEditor.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ActionSequenceEditor.Views.UIToolkit
{
    /// <summary>选择格式和路径以导出序列副本。</summary>
    public sealed class SequenceExportWindow : DialogWindowBase
    {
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
            if (getSourceName == null) throw new ArgumentNullException(nameof(getSourceName));
            if (tryExport == null) throw new ArgumentNullException(nameof(tryExport));
            var window = CreateInstance<SequenceExportWindow>(); window.catalog = catalog; window.getSourceName = getSourceName; window.tryExport = tryExport;
            window.minSize = new Vector2(360, 160); window.ShowUtility();
        }
        /// <summary>构建窗口的 UI Toolkit 控件树。</summary>
        public void CreateGUI()
        {
            if (tryExport == null) { LostBinding(); return; }
            Begin(EditorText.Export);
            rootVisualElement.Add(new HelpBox(EditorText.ExportHint, HelpBoxMessageType.Info));
            var formatIds = catalog.ExportIds();
            if (formatIds.Length == 0) { rootVisualElement.Add(new HelpBox(EditorText.NoExportFormats, HelpBoxMessageType.Warning)); return; }
            var choice = new DropdownField(EditorText.FileFormat, catalog.ExportLabels().ToList(), 0) { name = "export-format" };
            rootVisualElement.Add(choice);
            Finish(EditorText.Export, () =>
            {
                var formatId = formatIds[choice.index];
                var targetPath = EditorUtility.SaveFilePanelInProject(EditorText.Export, getSourceName() + "-Export", catalog.ExportExtension(formatId), EditorText.NewPathHint, catalog.DefaultSaveDirectory);
                if (ExportTo(formatId, targetPath)) Close();
            });
        }
        /// <summary>向指定路径导出副本。</summary>
        public bool ExportTo(string formatId, string targetPath) => tryExport(targetPath, formatId);
        /// <summary>窗口停用时解除绑定并释放状态。</summary>
        private void OnDisable() { tryExport = null; getSourceName = null; catalog = null; }
    }
}
