using System;
using System.IO;
using ActionSequenceEditor.Model;

namespace ActionSequenceEditor.Application
{
    /// <summary>共享作者图、保存基线与事务，所有宿主能力由显式端口注入。</summary>
    public sealed class SequenceSession : IDisposable
    {
        /// <summary>创建和还原文档快照的服务。</summary>
        private readonly ISequenceSnapshot snapshots;
        /// <summary>序列文档的读写入口。</summary>
        private readonly ISequenceRepository repository;
        /// <summary>保存撤销和重做记录的服务。</summary>
        private readonly IUndoHistory history;
        /// <summary>保存或读取会话恢复数据的服务。</summary>
        private readonly IRecoveryCodec recovery;
        /// <summary>标识由命令发起的编辑。</summary>
        private readonly object commandOwner = new object();
        /// <summary>当前尚未完成的编辑事务。</summary>
        private SequenceEditTransaction transaction;
        /// <summary>分别记录编辑起点、保存内容标识和已保存快照。</summary>
        private string editStartSnapshot, savedContentKey, savedSnapshot;
        /// <summary>与已读文档对应的版本字节。</summary>
        private byte[] revision;
        /// <summary>是否已释放此实例。</summary>
        private bool disposed;
        /// <summary>当前操作关联的序列。</summary>
        public ActionSequence Sequence { get; private set; }
        /// <summary>文档的资源路径。</summary>
        public string Path { get; private set; }
        /// <summary>用于识别过期状态的版本。</summary>
        public long Version { get; private set; }
        /// <summary>最近一次提交的版本标记。</summary>
        public long CommitVersion { get; private set; }
        /// <summary>文档内容是否偏离已保存基线。</summary>
        public bool IsDirty => Sequence != null && snapshots.GetContentKey(Sequence) != savedContentKey;
        /// <summary>是否有尚未结束的编辑事务。</summary>
        public bool IsEditing => transaction != null;
        /// <summary>状态变化时通知订阅方。</summary>
        public event Action Changed;
        /// <summary>文档内容变化后的通知。</summary>
        public event Action ContentChanged;
        /// <summary>通知订阅方失败时报告的诊断。</summary>
        public string NotificationWarning { get; private set; }

        /// <summary>用创建和还原文档快照的服务和序列文档的读写入口初始化 SequenceSession。</summary>
        public SequenceSession(ISequenceSnapshot snapshots, ISequenceRepository repository, IUndoHistory history, IRecoveryCodec recovery)
        {
            this.snapshots = snapshots ?? throw new ArgumentNullException(nameof(snapshots));
            this.repository = repository ?? throw new ArgumentNullException(nameof(repository));
            this.history = history ?? throw new ArgumentNullException(nameof(history));
            this.recovery = recovery ?? throw new ArgumentNullException(nameof(recovery));
            history.Restored += OnRestored;
        }

        /// <summary>全部候选与基线先完成，再替换当前图；失败不影响现有会话。</summary>
        public void Open(SequenceOpenData source)
        {
            ThrowIfDisposed();
            var candidate = source?.Sequence;
            var snapshot = candidate == null ? null : snapshots.Capture(candidate);
            var contentKey = candidate == null ? null : snapshots.GetContentKey(candidate);
            var path = source?.Path;
            if (!string.IsNullOrEmpty(path)) path = repository.ValidatePath(path);
            history.Reset(snapshot);
            transaction = null; editStartSnapshot = null; Sequence = candidate; Path = path;
            revision = source?.Revision; savedContentKey = contentKey; savedSnapshot = snapshot;
            Notify();
        }

        /// <summary>提取重载后恢复会话所需的数据。</summary>
        public string CaptureRecovery()
        {
            ThrowIfDisposed();
            return Sequence == null ? "" : recovery.Encode(new SequenceRecovery
            {
                Version = 2, FormatId = "actioneditor.recovery.v2", Json = snapshots.Capture(Sequence), Path = Path,
                Saved = savedContentKey, SavedJson = savedSnapshot, Revision = revision == null ? null : Convert.ToBase64String(revision)
            });
        }

        /// <summary>从保存的恢复数据重建编辑会话。</summary>
        public void RestoreRecovery(string text)
        {
            ThrowIfDisposed();
            if (string.IsNullOrEmpty(text)) { Open(null); return; }
            var data = recovery.Decode(text);
            if (data == null || data.Version != 2 || data.FormatId != "actioneditor.recovery.v2" || data.SavedJson == null || data.Saved == null)
                throw new InvalidDataException("Unsupported recovery contract.");
            var candidate = snapshots.Restore(data.Json);
            var baseline = snapshots.Restore(data.SavedJson);
            if (snapshots.GetContentKey(baseline) != data.Saved) throw new InvalidDataException("Inconsistent recovery baseline.");
            var path = string.IsNullOrEmpty(data.Path) ? null : repository.ValidatePath(data.Path);
            var bytes = string.IsNullOrEmpty(data.Revision) ? null : Convert.FromBase64String(data.Revision);
            var snapshot = snapshots.Capture(candidate);
            history.Reset(snapshot);
            transaction = null; editStartSnapshot = null; Sequence = candidate; Path = path;
            savedContentKey = data.Saved; savedSnapshot = data.SavedJson; revision = bytes;
            Notify();
        }

        /// <summary>放弃尚未保存的更改。</summary>
        public void DiscardChanges()
        {
            ThrowIfDisposed();
            if (Sequence == null) return;
            var candidate = snapshots.Restore(savedSnapshot);
            history.Reset(snapshots.Capture(candidate));
            transaction = null; editStartSnapshot = null; Sequence = candidate; Notify();
        }

        /// <summary>为一次连续修改开启编辑事务。</summary>
        public void BeginEdit() => BeginEdit(commandOwner);
        /// <summary>为一次连续修改开启编辑事务。</summary>
        public SequenceEditTransaction BeginEdit(object owner)
        {
            ThrowIfDisposed();
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            if (Sequence == null) return null;
            if (transaction != null) return ReferenceEquals(transaction.Owner, owner) ? transaction : null;
            editStartSnapshot = snapshots.Capture(Sequence);
            return transaction = new SequenceEditTransaction(this, owner);
        }
        /// <summary>判断事务是否属于当前会话。</summary>
        internal bool Owns(SequenceEditTransaction token) => !disposed && token != null && ReferenceEquals(transaction, token);
        /// <summary>结束指定的编辑事务。</summary>
        public void EndEdit(string label = "Edit document")
        {
            if (transaction != null && ReferenceEquals(transaction.Owner, commandOwner)) Commit(transaction, label);
        }
        /// <summary>确认本次修改并结束当前操作。</summary>
        internal void Commit(SequenceEditTransaction token, string label)
        {
            if (!Owns(token)) return;
            var before = editStartSnapshot;
            string after;
            bool changed;
            try
            {
                snapshots.ValidateAndInitialize(Sequence);
                after = snapshots.Capture(Sequence);
                changed = snapshots.GetContentKey(snapshots.Restore(before)) != snapshots.GetContentKey(Sequence);
                if (changed) history.Record(before, after, label);
            }
            catch { Cancel(token); throw; }
            transaction = null; editStartSnapshot = null;
            if (changed) Notify();
        }
        /// <summary>在会话管理的事务内修改文档。</summary>
        public void Edit(string label, Action action)
        {
            ThrowIfDisposed();
            if (action == null) throw new ArgumentNullException(nameof(action));
            var owns = transaction == null;
            if (!owns && !ReferenceEquals(transaction.Owner, commandOwner))
                throw new InvalidOperationException("请先完成或取消当前手势，再执行独立编辑命令。");
            var token = BeginEdit(commandOwner);
            if (token == null) throw new InvalidOperationException("没有打开的文档。");
            try { action(); if (owns) token.Commit(label); }
            catch { token.Cancel(); throw; }
        }
        /// <summary>取消当前编辑并还原操作前状态。</summary>
        public void CancelEdit()
        {
            if (transaction != null && ReferenceEquals(transaction.Owner, commandOwner)) Cancel(transaction);
        }
        /// <summary>放弃未提交的操作。</summary>
        internal void Cancel(SequenceEditTransaction token)
        {
            if (!Owns(token)) return;
            var candidate = snapshots.Restore(editStartSnapshot);
            transaction = null; editStartSnapshot = null; Sequence = candidate; Notify();
        }
        /// <summary>撤销历史恢复后同步文档。</summary>
        private void OnRestored(string snapshot)
        {
            if (disposed || string.IsNullOrEmpty(snapshot)) return;
            var candidate = snapshots.Restore(snapshot);
            transaction = null; editStartSnapshot = null; Sequence = candidate; Notify();
        }

        /// <summary>将当前文档写回来源路径。</summary>
        public void Save(string target = null)
        {
            ThrowIfDisposed();
            if (Sequence == null) throw new InvalidOperationException("没有打开的文档。");
            if (IsEditing) throw new InvalidOperationException("请先完成或取消当前编辑，再保存。");
            target = repository.ValidatePath(target ?? Path);
            var same = string.Equals(target, Path, StringComparison.OrdinalIgnoreCase);
            var committed = repository.Commit(target, Sequence, same ? revision : null);
            // 先推进已提交基线再导入，导入失败不可让下一次误覆盖未知字节。
            CommitVersion++;
            Path = target; revision = committed.Revision; savedContentKey = committed.ContentKey; savedSnapshot = committed.Snapshot;
            try { repository.Import(target); }
            finally { Notify(false); }
        }
        /// <summary>保存只发布会话状态，不能因刷新通知释放正在预览的资源或选择。</summary>
        private void Notify(bool content = true)
        {
            Version++;
            var warnings = new System.Collections.Generic.List<string>();
            if (content) Publish(ContentChanged);
            Publish(Changed);
            NotificationWarning = warnings.Count == 0 ? null : string.Join("; ", warnings);
            void Publish(Action listeners)
            {
                foreach (var listener in listeners?.GetInvocationList() ?? Array.Empty<Delegate>())
                    try { ((Action)listener)(); } catch (Exception error) { warnings.Add(error.Message); }
            }
        }
        /// <summary>防止已释放的实例继续接受操作。</summary>
        private void ThrowIfDisposed() { if (disposed) throw new ObjectDisposedException(nameof(SequenceSession)); }
        /// <summary>解除绑定并释放本实例持有的资源。</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true; history.Restored -= OnRestored; history.Dispose();
            transaction = null; editStartSnapshot = null; Sequence = null;
            Changed = null; ContentChanged = null;
        }
    }

    /// <summary>已解析来源由宿主提供，会话不读取 Unity 资源或文件。</summary>
    public sealed class SequenceOpenData
    {
        /// <summary>当前操作关联的序列。</summary>
        public ActionSequence Sequence { get; }
        /// <summary>文档的资源路径。</summary>
        public string Path { get; }
        /// <summary>与已读文档对应的版本字节。</summary>
        private readonly byte[] revision;
        /// <summary>上次读到或写入的文件版本。</summary>
        public byte[] Revision => revision == null ? null : (byte[])revision.Clone();
        /// <summary>用当前处理的序列和读写所用的文件路径初始化 SequenceOpenData。</summary>
        public SequenceOpenData(ActionSequence sequence, string path = null, byte[] revision = null)
        { Sequence = sequence; Path = path; this.revision = revision == null ? null : (byte[])revision.Clone(); }
    }
}
