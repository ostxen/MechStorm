using System;
using System.Linq;
using ActionSequenceEditor.Model;
using ActionSequenceEditor.Presentation;
using UnityEditor;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>文档弹窗只读目录与输入约束，不持有会话或执行文档操作。</summary>
    public sealed class SequenceDialogCatalog : ISequenceDialogCatalog
    {
        /// <summary>取得设置中的默认保存目录。</summary>
        private readonly Func<string> saveDirectory;
        /// <summary>用取得设置中的默认保存目录初始化 SequenceDialogCatalog。</summary>
        public SequenceDialogCatalog(Func<string> saveDirectory = null) => this.saveDirectory = saveDirectory;
        /// <summary>每次打开面板时读取最新偏好；配置目录已移动时退回 Assets，不创建目录。</summary>
        public string DefaultSaveDirectory
        {
            get
            {
                var path = saveDirectory?.Invoke()?.Replace('\\', '/').TrimEnd('/');
                return path != null && (path == "Assets" || path.StartsWith("Assets/", StringComparison.Ordinal))
                    && !path.Split('/').Contains("..") && AssetDatabase.IsValidFolder(path) ? path : "Assets";
            }
        }
        /// <summary>列出可用于创建文档的序列类型。</summary>
        public Type[] CreationTypes() => ActionSequenceEditorTypeCatalog.DerivedFrom(typeof(ActionSequence)).Select(i => i.type)
            .Where(SequenceFactory.CanCreate)
            .Distinct().OrderByDescending(t => t == typeof(BasicSequence)).ThenBy(t => t.FullName, StringComparer.Ordinal).ToArray();
        /// <summary>确认目标可用于创建新文件。</summary>
        public string ValidateNewPath(string path) => new SequenceFileRepository().ValidateNewPath(path);
        /// <summary>仅检查文档扩展名，不解析文件内容。</summary>
        public bool HasSupportedDocumentExtension(string path) => SequenceFileRepository.HasSupportedFileExtension(path);
        /// <summary>列出已登记的序列文档路径。</summary>
        public string[] DocumentPaths() => AssetDatabase.FindAssets("l:" + SequenceFileRepository.FileLabel + " t:TextAsset", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath).Where(HasSupportedDocumentExtension).OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
        /// <summary>可用于导出的格式标识。</summary>
        public string[] ExportIds() => SequenceFormats.Registry.Exportable.Select(f => f.Id).ToArray();
        /// <summary>导出格式在菜单中显示的名称。</summary>
        public string[] ExportLabels() => SequenceFormats.Registry.Exportable.Select(f => f.DisplayName).ToArray();
        /// <summary>返回指定导出格式的扩展名。</summary>
        public string ExportExtension(string id) => SequenceFormats.Registry.ById(id).Extension.TrimStart('.');

        /// <summary>文件名策略只约束创建请求，视图不解释文件系统规则。</summary>
        public string ValidateName(string value)
        {
            var name = value?.Trim();
            if (string.IsNullOrEmpty(name) || name.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0 || name == "." || name == "..")
                throw new ArgumentException("Invalid document name.", nameof(value));
            return name;
        }

    }
}
