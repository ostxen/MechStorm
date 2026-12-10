using System;
using ActionSequenceEditor.Model;

namespace ActionSequenceEditor.Application
{
    /// <summary>属性变更进入作者事务，路径重验所属图与锁定状态。</summary>
    public sealed class PropertyEditing
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SequenceSession session;
        /// <summary>创建和复制字段值所用的服务。</summary>
        private readonly IPropertyValueFactory values;
        /// <summary>当前操作关联的序列。</summary>
        public ActionSequence Sequence => session.Sequence;
        /// <summary>用于识别过期状态的版本。</summary>
        public long Version => session.Version;
        /// <summary>是否有尚未结束的编辑事务。</summary>
        public bool IsEditing => session.IsEditing;
        /// <summary>用当前编辑的序列会话和创建和复制字段值所用的服务初始化 PropertyEditing。</summary>
        public PropertyEditing(SequenceSession session, IPropertyValueFactory values)
        { this.session = session ?? throw new ArgumentNullException(nameof(session)); this.values = values ?? throw new ArgumentNullException(nameof(values)); }
        /// <summary>在编辑会话内应用字段变更。</summary>
        public void Change(Action change) => session.Edit("Edit properties", change);
        /// <summary>创建集合的新元素。</summary>
        public object CreateElement(Type type) => values.Create(type);
        /// <summary>为编辑生成独立的字段值。</summary>
        public object CopyValue(object value) => values.Copy(value);
    }
}
