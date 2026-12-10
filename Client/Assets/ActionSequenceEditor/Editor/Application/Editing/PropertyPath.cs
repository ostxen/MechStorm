using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using ActionSequenceEditor.Model;

namespace ActionSequenceEditor.Application
{
    /// <summary>写入时逐段解析，并把嵌套值类型写回所属对象。</summary>
    public sealed class PropertyPath : IEquatable<PropertyPath>
    {
        /// <summary>提供当前对象所需的编辑操作。</summary>
        private readonly PropertyEditing editing;
        /// <summary>在访问时取得属性路径根对象的回调。</summary>
        private readonly Func<object> root;
        /// <summary>多选时一同编辑的对象。</summary>
        private readonly object[] peers;
        /// <summary>从根对象到字段的访问路径。</summary>
        private readonly object[] segments;
        /// <summary>判断路径是否仍指向当前目标。</summary>
        private readonly Func<bool> current;
        /// <summary>用提供当前对象所需的编辑操作和当前字段值初始化 PropertyPath。</summary>
        public PropertyPath(PropertyEditing editing, object value, IEnumerable<object> peers = null, Func<bool> current = null)
            : this(editing, () => value, Array.Empty<object>(), peers?.Where(p => !ReferenceEquals(p, value)).ToArray() ?? Array.Empty<object>(), current) { }
        /// <summary>用提供当前对象所需的编辑操作和属性路径的起始对象初始化 PropertyPath。</summary>
        private PropertyPath(PropertyEditing editing, Func<object> root, object[] segments, object[] peers, Func<bool> current)
        { this.editing = editing; this.root = root; this.segments = segments; this.peers = peers; this.current = current; }
        /// <summary>定位指定字段。</summary>
        public PropertyPath Field(FieldInfo field) => new PropertyPath(editing, root, segments.Concat(new object[] { field }).ToArray(), peers, current);
        /// <summary>定位集合中的指定元素。</summary>
        public PropertyPath Element(int index) => new PropertyPath(editing, root, segments.Concat(new object[] { index }).ToArray(), peers, current);
        /// <summary>IMGUI每次布局会重建路径，但同一根和字段序列仍指向同一输入。</summary>
        public bool SameLocation(PropertyPath other) => other != null && ReferenceEquals(editing, other.editing)
            && ReferenceEquals(root(), other.root()) && segments.SequenceEqual(other.segments)
            && peers.Length == other.peers.Length && peers.Zip(other.peers, ReferenceEquals).All(equal => equal);
        /// <summary>判断两者是否代表同一个值。</summary>
        public bool Equals(PropertyPath other) => SameLocation(other);
        /// <summary>判断两者是否代表同一个值。</summary>
        public override bool Equals(object other) => other is PropertyPath path && SameLocation(path);
        /// <summary>键只取根引用和不可变路径段，值类型装箱及作者值变化不改变路径身份。</summary>
        public override int GetHashCode()
        {
            unchecked
            {
                var hash = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(editing);
                var value = root();
                hash = hash * 397 ^ (value == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(value));
                foreach (var segment in segments) hash = hash * 397 ^ segment.GetHashCode();
                foreach (var peer in peers) hash = hash * 397 ^ System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(peer);
                return hash;
            }
        }
        /// <summary>读取路径指向的值。</summary>
        private static object Get(object owner, object segment)
        {
            if (owner == null) throw new InvalidOperationException("属性路径的父对象已为空。");
            return segment is FieldInfo field ? field.GetValue(owner) : ((IList)owner)[(int)segment];
        }
        /// <summary>将值写回路径指向的位置。</summary>
        private static void Put(object owner, object segment, object value)
        {
            if (segment is FieldInfo field) field.SetValue(owner, value); else ((IList)owner)[(int)segment] = value;
        }
        /// <summary>读取当前内容。</summary>
        private object Read(object value)
        {
            foreach (var segment in segments) value = Get(value, segment); return value;
        }
        /// <summary>读取当前内容。</summary>
        public object Read() => Read(root());
        /// <summary>读取各个目标对应的字段值。</summary>
        public object[] ReadValues() => peers.Prepend(root()).Select(Read).ToArray();
        /// <summary>各目标的字段值是否不同。</summary>
        public bool IsMixed
        {
            get
            {
                try { return Mixed(peers.Select(peer => new PropertyPath(editing, () => peer, segments, Array.Empty<object>(), current))); }
                catch (Exception error) when (error is InvalidOperationException || error is ArgumentOutOfRangeException || error is IndexOutOfRangeException)
                { return true; }
            }
        }
        /// <summary>多选目标之间的值是否不同。</summary>
        public bool Mixed(IEnumerable<PropertyPath> others)
        {
            var value = Read(); return others.Any(path => !Equals(value, path.Read()));
        }
        /// <summary>确认路径仍属于当前编辑对象。</summary>
        public void ValidateOwner()
        {
            // 原生控件可能迟到提交；选择换代后不能写回先前的目标集合。
            if (current != null && !current()) throw new InvalidOperationException("属性选择已改变，请重新输入。");
            ValidateOwner(root());
            foreach (var peer in peers) ValidateOwner(peer);
        }
        /// <summary>确认路径仍属于当前编辑对象。</summary>
        private void ValidateOwner(object current)
        {
            if (current is IData data && !ReferenceEquals(current, editing.Sequence) && (editing.Sequence == null || !editing.Sequence.directables.Contains(data as IDirectable)))
                throw new InvalidOperationException("属性所属对象已不在当前文档中。");
            if (current is IDirectable directable && directable.IsLocked) throw new InvalidOperationException("属性所属对象已锁定。");
        }
        /// <summary>目标是否允许修改。</summary>
        public bool CanEdit
        {
            get
            {
                try { ValidateOwner(); ReadValues(); return true; }
                catch (Exception error) when (error is InvalidOperationException || error is ArgumentOutOfRangeException || error is IndexOutOfRangeException)
                { return false; }
            }
        }
        /// <summary>设置当前值或选择。</summary>
        public void Set(object value)
        {
            if (peers.Length != 0) { Write(value); return; }
            ValidateOwner();
            Set(root(), value);
        }
        /// <summary>设置当前值或选择。</summary>
        private void Set(object current, object value)
        {
            if (segments.Length == 0) throw new InvalidOperationException("不能替换属性根对象。");
            var owners = new object[segments.Length];
            for (var i = 0; i < segments.Length; i++) { owners[i] = current; current = Get(current, segments[i]); }
            Put(owners[segments.Length - 1], segments[segments.Length - 1], value);
            for (var i = segments.Length - 2; i >= 0; i--)
                if (owners[i + 1].GetType().IsValueType) Put(owners[i], segments[i], owners[i + 1]);
        }
        /// <summary>写入指定内容。</summary>
        public void Write(object value) => Transform(_ => editing.CopyValue(value));
        /// <summary>先重验整批路径并构造各自候选，再以一个事务写回，避免部分对象成功。</summary>
        public void Transform(Func<object, object> change)
        {
            ValidateOwner();
            var targets = peers.Prepend(root()).ToArray();
            var values = targets.Select(target => change(Read(target))).ToArray();
            editing.Change(() =>
            {
                ValidateOwner();
                for (var index = 0; index < targets.Length; index++) Set(targets[index], values[index]);
            });
        }
    }
}
