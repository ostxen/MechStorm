using ActionSequenceEditor.Model;
using System;
using System.IO;
using ActionSequenceEditor.Serialization;
using ActionSequenceEditor.Application;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>导出隔离副本，可靠创建新目标，不修改共享会话。</summary>
    public sealed class SequenceExportService : ISequenceExporter
    {
        /// <summary>实际执行文件读写的接口。</summary>
        private readonly IFileOperations files;
        /// <summary>查找文档格式的注册表。</summary>
        private readonly SequenceFormatRegistry registry;
        /// <summary>用实际执行文件读写的接口和查找文档格式的注册表初始化 SequenceExportService。</summary>
        public SequenceExportService(IFileOperations files = null, SequenceFormatRegistry registry = null)
        { this.files = files ?? new LocalFileOperations(); this.registry = registry ?? SequenceFormats.Registry; }

        /// <summary>按所选格式导出独立副本。</summary>
        public void Export(ActionSequence document, string sourcePath, string target, string formatId)
        {
            var format = registry.ById(formatId);
            if (!format.CanExport || !format.CanWrite) throw new InvalidOperationException(EditorText.UnsupportedExport);
            var store = new SequenceFileRepository(files);
            target = SequenceFileRepository.ValidatePath(target, format);
            if (!string.IsNullOrEmpty(sourcePath) && string.Equals(target, SequenceFileRepository.ValidatePath(sourcePath), StringComparison.OrdinalIgnoreCase))
                throw new IOException(EditorText.ExportSourceTarget);
            store.ValidateNewPath(target, format);
            var snapshot = SequenceCopy.Capture(document, true);
            var expected = JsonValueConverter.Capture(snapshot, typeof(ActionSequence), SequenceFormats.Context).ContentKey();
            new AtomicFileWriter(files).Save(target, () => format.Serialize(snapshot, new SequenceFormatOptions(false), SequenceFormats.Context), bytes =>
            {
                if (format.CanRead)
                {
                    var loaded = format.Deserialize(bytes, SequenceFormats.Context);
                    if (loaded == null || loaded.GetType() != snapshot.GetType()
                        || JsonValueConverter.Capture(loaded, typeof(ActionSequence), SequenceFormats.Context).ContentKey() != expected)
                        throw new InvalidDataException(EditorText.ExportReadbackFailed);
                }
                store.ValidateNewPath(target, format);
            }, createOnly: true);
        }
    }
}
