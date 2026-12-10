using System;
using System.IO;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>提供保存序列所需的文件操作；调用方决定是替换已有文件还是创建新文件。</summary>
    public interface IFileOperations
    {
        /// <summary>检查指定路径是否存在文件。</summary>
        bool Exists(string path);
        /// <summary>写入本次保存的暂存文件。</summary>
        void Write(string path, byte[] bytes);
        /// <summary>读取目标文件的全部字节。</summary>
        byte[] Read(string path);
        /// <summary>以已校验的暂存文件替换目标。</summary>
        void Replace(string staged, string target);
        /// <summary>将暂存文件移到尚不存在的目标路径。</summary>
        void Move(string staged, string target);
        /// <summary>删除指定目标。</summary>
        void Delete(string path);
    }

    /// <summary>在目标目录写入临时文件，读回校验后再替换或移到目标路径。</summary>
    public sealed class AtomicFileWriter
    {
        /// <summary>实际执行文件读写的接口。</summary>
        private readonly IFileOperations files;
        /// <summary>用实际执行文件读写的接口初始化 AtomicFileWriter。</summary>
        public AtomicFileWriter(IFileOperations files = null) { this.files = files ?? new LocalFileOperations(); }

        /// <summary>提供 expectedCurrent 时，比对目标与上次读取的字节；createOnly 模式不覆盖已有文件。</summary>
        public void Save(string target, Func<byte[]> serialize, Action<byte[]> validate, byte[] expectedCurrent = null, bool createOnly = false)
        {
            if (string.IsNullOrWhiteSpace(target)) throw new ArgumentException("Missing target.", nameof(target));
            var bytes = serialize();
            if (bytes == null || bytes.Length == 0) throw new InvalidDataException("Empty serialization is not a valid document.");
            validate(bytes);
            var exists = files.Exists(target);
            if (createOnly && exists) throw new IOException("Create target already exists.");
            if (expectedCurrent != null && (!exists || !Equal(files.Read(target), expectedCurrent)))
                throw new IOException("Document changed on disk; refusing to overwrite external edits.");
            var staged = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                files.Write(staged, bytes);
                var written = files.Read(staged);
                if (!Equal(bytes, written)) throw new IOException("Staged document differs from serialized bytes.");
                validate(written);
                // 再次检查暂存期间的外部修改。此检查不锁住目标，不能排除检查与替换之间的写入。
                if (createOnly && files.Exists(target)) throw new IOException("Create target appeared during save.");
                if (expectedCurrent != null && (!files.Exists(target) || !Equal(files.Read(target), expectedCurrent)))
                    throw new IOException("Document changed during save.");
                if (exists)
                {
                    try { files.Replace(staged, target); }
                    catch (IOException e)
                    {
                        throw new IOException("原子替换文档失败（HRESULT 0x" + e.HResult.ToString("X8")
                            + "）。请检查文件占用或权限；提交结果需核对，未自动重试。", e);
                    }
                }
                else files.Move(staged, target);
            }
            finally
            {
                if (files.Exists(staged)) files.Delete(staged);
            }
        }

        /// <summary>比较两份字节内容是否一致。</summary>
        private static bool Equal(byte[] left, byte[] right)
        {
            if (left.Length != right.Length) return false;
            for (var i = 0; i < left.Length; i++) if (left[i] != right[i]) return false;
            return true;
        }
    }
}
