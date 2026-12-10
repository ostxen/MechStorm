using System;
using System.Collections.Generic;
using System.Linq;
using ActionSequenceEditor.Model;

namespace ActionSequenceEditor.Application
{
    /// <summary>选择归共享作者会话，捕获和悬停不在这里保存。</summary>
    public sealed class SelectionState : IDisposable
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SequenceSession session;
        /// <summary>用当前编辑的序列会话初始化 SelectionState。</summary>
        public SelectionState(SequenceSession session = null)
        {
            this.session = session;
            if (session != null) session.ContentChanged += OnContentChanged;
        }
        /// <summary>文档内容变化后同步状态。</summary>
        private void OnContentChanged() => Retain(session.Sequence);
        /// <summary>解除绑定并释放本实例持有的资源。</summary>
        public void Dispose() { if (session != null) session.ContentChanged -= OnContentChanged; }
        /// <summary>按选择顺序保存的节点。</summary>
        private readonly List<IDirectable> items = new List<IDirectable>();
        /// <summary>供调用方读取的条目。</summary>
        public IDirectable[] Items => items.ToArray();
        /// <summary>当前条目数量。</summary>
        public int Count => items.Count;
        /// <summary>用于识别过期状态的版本。</summary>
        public long Version { get; private set; }
        /// <summary>当前选择中的首个节点。</summary>
        public IDirectable First => items.Count == 0 ? null : items[0];
        /// <summary>给定节点能否加入现有多选。</summary>
        public bool CanMultipleSelect { get; set; }
        /// <summary>请求在属性面板中展示当前选择。</summary>
        public event Action InspectorRequested;
        /// <summary>状态变化时通知订阅方。</summary>
        public event Action Changed;
        /// <summary>判断指定对象是否在集合内。</summary>
        public bool Contains(IDirectable item) => items.Contains(item);
        /// <summary>计算点击后应选中的候选节点。</summary>
        public IDirectable[] ClickCandidate(IDirectable item, bool add, bool retainSelected)
        {
            if (item == null) return Array.Empty<IDirectable>();
            if (retainSelected && items.Contains(item)) return Items;
            return add ? items.Concat(new[] { item }).Distinct().ToArray() : new[] { item };
        }
        /// <summary>设置当前值或选择。</summary>
        public bool Set(IDirectable[] selected, bool allowMultiple)
        {
            var next = selected?.Where(item => item != null).Distinct().ToArray() ?? Array.Empty<IDirectable>();
            var changed = !next.SequenceEqual(items);
            if (allowMultiple && !changed) return false;
            items.Clear(); items.AddRange(next);
            CanMultipleSelect = allowMultiple && items.Count == 1 && items[0] is not ActionClip;
            if (changed) { Version++; Changed?.Invoke(); }
            if (allowMultiple && changed && selected != null) InspectorRequested?.Invoke();
            return changed;
        }
        /// <summary>仅保留满足条件的选择。</summary>
        public void Retain(ActionSequence document)
        {
            var removed = items.RemoveAll(item => document == null || !document.directables.Contains(item));
            if (items.Count != 1 || items[0] is ActionClip) CanMultipleSelect = false;
            if (removed != 0) { Version++; Changed?.Invoke(); }
        }
    }
}
