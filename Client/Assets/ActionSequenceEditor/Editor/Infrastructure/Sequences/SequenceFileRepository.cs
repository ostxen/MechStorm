using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using ActionSequenceEditor.Model;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Serialization;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>统一文档路径、严格读回、字节提交及Unity导入边界。</summary>
    public sealed class SequenceFileRepository : ISequenceRepository
    {
        /// <summary>实际执行文件读写的接口。</summary>
        private readonly IFileOperations files;
        /// <summary>文档写入后执行资源导入的回调。</summary>
        private readonly Action<string> import;
        /// <summary>用于索引已验证序列文档的资源标签。</summary>
        internal const string FileLabel = "ActionSequence";
        /// <summary>保留已有标签，只登记已验证的项目文档。</summary>
        internal static void RegisterFile(TextAsset asset)
        {
            var labels = AssetDatabase.GetLabels(asset);
            if (!labels.Contains(FileLabel)) AssetDatabase.SetLabels(asset, labels.Append(FileLabel).ToArray());
        }
        /// <summary>选择器与仓储共享扩展名规则，避免绕过真实打开入口的过滤。</summary>
        public static bool HasSupportedFileExtension(string path) => string.Equals(Path.GetExtension(path), ".json", StringComparison.OrdinalIgnoreCase);
        /// <summary>用实际执行文件读写的接口和文档写入后执行资源导入的回调初始化 SequenceFileRepository。</summary>
        public SequenceFileRepository(IFileOperations files = null, Action<string> import = null)
        {
            this.files = files ?? new LocalFileOperations();
            this.import = import ?? (path => AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate));
        }
        /// <summary>检查目标路径是否符合文档约束。</summary>
        string ISequenceRepository.ValidatePath(string path) => ValidatePath(path);
        /// <summary>来源图与版本必须由同一批字节产生，不能将缓存资源配上较新的版本。</summary>
        public SequenceOpenData Read(string path)
        {
            path = ValidatePath(path);
            var bytes = files.Read(path);
            var candidate = SequenceJsonCodec.Decode(new UTF8Encoding(false, true).GetString(bytes));
            return new SequenceOpenData(candidate, path, bytes);
        }
        /// <summary>从已有资源读取序列和对应的文件版本。</summary>
        public SequenceOpenData ReadSource(TextAsset text)
        {
            if (text == null) return null;
            var path = GetPath(text);
            return string.IsNullOrEmpty(path) ? new SequenceOpenData(SequenceJsonCodec.Decode(text.text)) : Read(path);
        }
        /// <summary>取得资源在项目中的路径。</summary>
        public string GetPath(TextAsset text)
        {
            var path = text == null ? null : AssetDatabase.GetAssetPath(text);
            return string.IsNullOrEmpty(path) ? null : ValidatePath(path);
        }
        /// <summary>加载所选语言的文本目录。</summary>
        public TextAsset Load(string path) => string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<TextAsset>(path);

        /// <summary>校验后写入文档并返回与落盘字节对应的版本。</summary>
        public SequenceCommit Commit(string path, ActionSequence document, byte[] expectedCurrent)
        {
            path = ValidatePath(path);
            if (expectedCurrent == null) ValidateNewPath(path);
            var serialized = SequenceJsonCodec.CreateSaveSnapshot(document);
            new AtomicFileWriter(files).Save(path, () => new UTF8Encoding(false).GetBytes(serialized), data =>
            {
                var decoded = SequenceJsonCodec.Decode(new UTF8Encoding(false, true).GetString(data));
                if (decoded.GetType() != document.GetType()) throw new InvalidDataException("文档类型读回不一致。");
                var differences = SequenceJsonCodec.ReadbackDifferences(serialized, decoded);
                if (differences.Length != 0) throw new InvalidDataException("JSON 读回内容不一致，拒绝提交。差异字段：" + string.Join(", ", differences.Take(8)));
                if (expectedCurrent == null) ValidateNewPath(path);
            }, expectedCurrent, createOnly: expectedCurrent == null);
            // 基线取本次已提交字节，不能将更晚的外部写入冒认为自身版本。
            return new SequenceCommit(serialized, SequenceJsonCodec.GetSnapshotContentKey(serialized), new UTF8Encoding(false).GetBytes(serialized));
        }
        /// <summary>把已写入的文档导入资源数据库。</summary>
        public void Import(string path)
        {
            try
            {
                import(path);
                var asset = Load(path);
                if (asset == null) throw new IOException("Unity 未返回文档资源。");
                RegisterFile(asset);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or UnityEngine.UnityException)
            { throw new IOException("文档字节已提交，但 Unity 导入失败。请检查目标，不要重复创建。", error); }
        }
        /// <summary>确认目标可用于创建新文件。</summary>
        public string ValidateNewPath(string path, ISequenceFormat format = null)
        {
            path = ValidatePath(path, format);
            if (files.Exists(path) || Directory.Exists(path) || files.Exists(path + ".meta"))
                throw new IOException("目标或对应 meta 已存在，拒绝覆盖。请使用新文件名。");
            return path;
        }
        /// <summary>检查目标路径是否符合文档约束。</summary>
        public static string ValidatePath(string path, ISequenceFormat format = null)
        {
            path = path?.Replace('\\', '/');
            if (string.IsNullOrWhiteSpace(path)) throw new InvalidOperationException("请先选择保存路径。");
            var parts = path.Split('/');
            if (parts.Length < 2 || parts[0] != "Assets" || parts.Any(p => p.Length == 0 || p == ".." || p.EndsWith(".", StringComparison.Ordinal) && p != "."
                || p.EndsWith(" ", StringComparison.Ordinal) || p.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
                throw new ArgumentException("文档必须保存在 Assets 下已有目录中。");
            path = string.Join("/", parts.Where(p => p != "."));
            if (format == null) SequenceFormats.Registry.EditablePath(path);
            else if (!string.Equals(Path.GetExtension(path), format.Extension, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("目标扩展名与文件格式不符。");
            if (!Directory.Exists(Path.GetDirectoryName(path))) throw new ArgumentException("请选择已有目录。");
            if (path.StartsWith("Assets/CombatEditor/", StringComparison.OrdinalIgnoreCase) || path.StartsWith("Assets/ScriptableObjects/", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("原始 Combat/ScriptableObjects 资源不在编辑范围内。");
            for (var directory = Path.GetDirectoryName(path); !string.IsNullOrEmpty(directory); directory = Path.GetDirectoryName(directory))
                if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0) throw new ArgumentException("不允许链接目录作为文档目标。");
            return path;
        }
    }
}
