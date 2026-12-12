using System;
using System.IO;

namespace ActionSequenceEditor.Application
{
    /// <summary>文档动作统一返回结果，明确取消、失败和已提交但导入失败。</summary>
    public readonly struct SequenceOperationResult
    {
        /// <summary>操作是否成功完成。</summary>
        public bool Succeeded { get; }
        /// <summary>用户是否取消了操作。</summary>
        public bool Cancelled { get; }
        /// <summary>文档字节是否已写入目标路径。</summary>
        public bool BytesCommitted { get; }
        /// <summary>本次操作的错误说明。</summary>
        public string Error { get; }
        /// <summary>导致操作失败的异常。</summary>
        public Exception Exception { get; }
        /// <summary>用操作是否成功完成和用户是否取消了操作初始化 SequenceOperationResult。</summary>
        private SequenceOperationResult(bool succeeded, bool cancelled, bool committed, Exception error)
        { Succeeded = succeeded; Cancelled = cancelled; BytesCommitted = committed; Exception = error; Error = error?.Message; }
        /// <summary>构建成功结果。</summary>
        public static SequenceOperationResult Success(bool committed = false) => new SequenceOperationResult(true, false, committed, null);
        /// <summary>放弃未提交的操作。</summary>
        public static SequenceOperationResult Cancel() => new SequenceOperationResult(false, true, false, null);
        /// <summary>保留失败原因并返回操作结果。</summary>
        public static SequenceOperationResult Failure(Exception error, bool committed = false) => new SequenceOperationResult(false, false, committed, error);
    }

    /// <summary>协调文档生命周期，不选择路径、不读取资源或操作窗口。</summary>
    public sealed class SequenceLifecycle
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SequenceSession session;
        /// <summary>序列文档的读写入口。</summary>
        private readonly ISequenceRepository repository;
        /// <summary>写入导出副本的服务。</summary>
        private readonly ISequenceExporter exporter;
        /// <summary>创建所需实例的工厂。</summary>
        private readonly ISequenceFactory factory;
        /// <summary>用当前编辑的序列会话和序列文档的读写入口初始化 SequenceLifecycle。</summary>
        public SequenceLifecycle(SequenceSession session, ISequenceRepository repository, ISequenceExporter exporter, ISequenceFactory factory)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.repository = repository ?? throw new ArgumentNullException(nameof(repository));
            this.exporter = exporter ?? throw new ArgumentNullException(nameof(exporter));
            this.factory = factory ?? throw new ArgumentNullException(nameof(factory));
        }
        /// <summary>新文件的创建与导入先完成，再请求宿主显式打开；失败不切换当前会话。</summary>
        public SequenceOperationResult Create(Type type, string target)
        {
            if (string.IsNullOrEmpty(target)) return SequenceOperationResult.Cancel();
            var committed = false;
            if (session.IsEditing) return SequenceOperationResult.Failure(new InvalidOperationException("请先完成或取消当前编辑，再创建文档。"));
            try
            {
                target = repository.ValidatePath(target);
                repository.Commit(target, factory.Create(type), null);
                committed = true;
                repository.Import(target);
                return SequenceOperationResult.Success(true);
            }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
            { return SequenceOperationResult.Failure(error, committed); }
        }
        /// <summary>打开指定序列。</summary>
        public SequenceOperationResult Open(string path)
        {
            if (string.IsNullOrEmpty(path)) return SequenceOperationResult.Cancel();
            RequireSwitch();
            SequenceOpenData source;
            try { source = repository.Read(path); }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
            { return SequenceOperationResult.Failure(error); }
            return Open(source);
        }
        /// <summary>打开指定序列。</summary>
        public SequenceOperationResult Open(SequenceOpenData source)
        {
            RequireSwitch();
            session.Open(source);
            return SequenceOperationResult.Success();
        }
        /// <summary>检查是否允许离开当前文档。</summary>
        private void RequireSwitch()
        {
            if (session.IsEditing) throw new InvalidOperationException("请先完成或取消当前编辑，再切换文档。");
        }
        /// <summary>将当前文档写回来源路径。</summary>
        public SequenceOperationResult Save(string target = null)
        {
            var committed = session.CommitVersion;
            try { session.Save(target); return SequenceOperationResult.Success(true); }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
            { return SequenceOperationResult.Failure(error, session.CommitVersion != committed); }
        }
        /// <summary>将当前文档保存到新路径。</summary>
        public SequenceOperationResult SaveAs(string target)
        {
            if (string.IsNullOrEmpty(target)) return SequenceOperationResult.Cancel();
            try { target = repository.ValidatePath(target); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            { return SequenceOperationResult.Failure(error); }
            if (string.Equals(target, session.Path, StringComparison.OrdinalIgnoreCase))
                return SequenceOperationResult.Failure(new InvalidOperationException("另存为必须选择新目标。"));
            return Save(target);
        }
        /// <summary>按所选格式导出独立副本。</summary>
        public SequenceOperationResult Export(string target, string formatId)
        {
            if (string.IsNullOrEmpty(target)) return SequenceOperationResult.Cancel();
            if (session.Sequence == null) return SequenceOperationResult.Failure(new InvalidOperationException("没有打开的文档。"));
            if (session.IsEditing) return SequenceOperationResult.Failure(new InvalidOperationException("请先完成或取消当前编辑，再导出。"));
            try { exporter.Export(session.Sequence, session.Path, target, formatId); }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
            { return SequenceOperationResult.Failure(error); }
            return SequenceOperationResult.Success(true);
        }
    }
}
