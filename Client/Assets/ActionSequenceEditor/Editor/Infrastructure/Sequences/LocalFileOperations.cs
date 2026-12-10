using System.IO;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>执行物理文件操作；暂存文件独占创建并刷新至磁盘。</summary>
    public sealed class LocalFileOperations : IFileOperations
    {
        /// <summary>检查指定路径是否存在文件。</summary>
        public bool Exists(string path) => File.Exists(path);
        /// <summary>读取目标文件的全部字节。</summary>
        public byte[] Read(string path) => File.ReadAllBytes(path);
        /// <summary>独占创建暂存文件并将字节刷新到磁盘。</summary>
        public void Write(string path, byte[] bytes)
        {
            using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush(true);
        }
        /// <summary>以已校验的暂存文件替换目标。</summary>
        public void Replace(string staged, string target) => File.Replace(staged, target, null);
        /// <summary>将暂存文件移到尚不存在的目标路径。</summary>
        public void Move(string staged, string target) => File.Move(staged, target);
        /// <summary>删除指定目标。</summary>
        public void Delete(string path) => File.Delete(path);
    }
}
