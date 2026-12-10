using System;
using ActionSequenceEditor.Application;
using UnityEditor;
using UnityEngine;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>仅用于 Unity Undo 存储，不作为 Inspector 选择代理。</summary>
    public sealed class SequenceUndoState : ScriptableObject { 
        /// <summary>用于还原内容的快照。</summary>
        [TextArea] public string Snapshot; }

    /// <summary>隐藏对象和全局 Undo 订阅由本适配器独占并释放。</summary>
    public sealed class UnityUndoHistory : IUndoHistory
    {
        /// <summary>当前操作共享的状态。</summary>
        private SequenceUndoState state;
        /// <summary>上次观察到的撤销快照。</summary>
        private string observedSnapshot;
        /// <summary>是否已释放此实例。</summary>
        private bool disposed;
        /// <summary>撤销或重做恢复快照后的通知。</summary>
        public event Action<string> Restored;
        /// <summary>初始化 UnityUndoHistory 所需的状态。</summary>
        public UnityUndoHistory() { Undo.undoRedoPerformed += OnUndoRedo; }
        /// <summary>恢复到初始状态。</summary>
        public void Reset(string snapshot)
        {
            if (disposed) throw new ObjectDisposedException(nameof(UnityUndoHistory));
            var next = snapshot == null ? null : ScriptableObject.CreateInstance<SequenceUndoState>();
            if (next != null) { next.hideFlags = HideFlags.HideAndDontSave; next.Snapshot = snapshot; }
            Release();
            state = next;
            observedSnapshot = snapshot;
        }
        /// <summary>把快照加入撤销历史。</summary>
        public void Record(string before, string after, string label)
        {
            if (state == null) throw new InvalidOperationException("撤销历史未绑定文档。");
            state.Snapshot = before;
            Undo.IncrementCurrentGroup(); var group = Undo.GetCurrentGroup();
            Undo.RegisterCompleteObjectUndo(state, label);
            state.Snapshot = after; EditorUtility.SetDirty(state); Undo.CollapseUndoOperations(group);
            observedSnapshot = after;
        }
        /// <summary>Unity通知所有会话；只替换实际被撤销的图，不能清除另一窗口的事务和选择。</summary>
        private void OnUndoRedo()
        {
            if (state == null || state.Snapshot == observedSnapshot) return;
            observedSnapshot = state.Snapshot;
            Restored?.Invoke(observedSnapshot);
        }
        /// <summary>释放当前持有的资源。</summary>
        private void Release()
        {
            if (state == null) return;
            Undo.ClearUndo(state); UnityEngine.Object.DestroyImmediate(state); state = null;
        }
        /// <summary>解除绑定并释放本实例持有的资源。</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true; Undo.undoRedoPerformed -= OnUndoRedo; Release();
        }
    }
}
