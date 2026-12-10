using System;
using System.Linq;
using ActionSequenceEditor.Model;

namespace ActionSequenceEditor.Application
{
    /// <summary>结构修改在共享会话中预检和提交，不访问窗口或全局状态。</summary>
    public sealed class StructureEditing
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SequenceSession session;
        /// <summary>当前选中的节点。</summary>
        private readonly Func<IDirectable[]> selection;

        /// <summary>用当前编辑的序列会话和当前选中的节点初始化 StructureEditing。</summary>
        public StructureEditing(SequenceSession session, Func<IDirectable[]> selection)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session)); this.selection = selection ?? throw new ArgumentNullException(nameof(selection)); 
        }
        /// <summary>判断指定对象是否在集合内。</summary>
        public bool Contains(IDirectable item) => StructureRules.Contains(session.Sequence, item);
        /// <summary>删除指定目标。</summary>
        public void Delete(IDirectable item) => DeleteOperation(item).Execute();
        /// <summary>执行已通过校验的节点删除。</summary>
        private void DeleteCore(IDirectable item)
        {
            if (item == null || item.IsLocked) throw new InvalidOperationException("锁定对象不能删除。");
            if (item is ActionGroup group) session.Sequence.RemoveRootContainer(group);
            else if (item is ActionTrack track)
            { if (track.Group == null) session.Sequence.RemoveRootContainer(track); else track.Group.Tracks.Remove(track); }
            else if (item is ActionClip clip && clip.Parent is ActionTrack owner) owner.Clips.Remove(clip);
        }
        /// <summary>准备可执行的创建操作。</summary>
        public EditOperation CreateOperation(object parent, Type type, float time = 0) => new EditOperation(session, "Create timeline item",
            () => CreationError(parent, type, time), () =>
            {
                if (parent is ActionSequence sequence && typeof(ActionTrack).IsAssignableFrom(type))
                {
                    var rootTrack = (ActionTrack)Activator.CreateInstance(type);
                    rootTrack.Name = DirectableTypeInfo.For(type).MenuName;
                    sequence.AddRootContainer(rootTrack);
                }
                else if (parent is ActionSequence document) document.AddGroup(type);
                else if (parent is ActionGroup group) group.AddTrack(type);
                else if (parent is ActionTrack track) track.AddClip(type, time);
            });
        /// <summary>说明指定类型为何不能附加到目标。</summary>
        private string CreationError(object parent, Type type, float time)
        {
            if (session.Sequence == null) return "没有打开的文档。";
            if (float.IsNaN(time) || float.IsInfinity(time) || time < 0) return "创建时间必须为有限非负值。";
            if (parent is ActionSequence sequence)
            {
                if (!ReferenceEquals(sequence, session.Sequence) || !StructureRules.AllowsParent(type, sequence.GetType()))
                    return "当前文档不能创建此根项。";
            }
            else if (parent is not IDirectable item || !Contains(item) || item.IsLocked) return "目标已失效或被锁定。";
            return StructureRules.AttachmentError(parent, type);
        }
        /// <summary>向序列添加分组。</summary>
        public ActionGroup AddGroup(Type type)
        {
            return (ActionGroup)Create(session.Sequence, type);
        }
        /// <summary>创建结果交给调用者决定选择和视域，作者用例不持有窗口状态。</summary>
        public IDirectable Create(object parent, Type type, float time = 0)
        {
            if (parent is ActionSequence sequence)
            {
                var index = sequence.RootContainers.Count;
                CreateOperation(sequence, type).Execute();
                return (IDirectable)sequence.RootContainers[index];
            }
            if (parent is ActionGroup group) return AddTrack(group, type);
            if (parent is ActionTrack track) return AddClip(track, type, time);
            throw new InvalidOperationException("没有有效创建目标。");
        }
        /// <summary>向容器添加轨道。</summary>
        public ActionTrack AddTrack(ActionGroup group, Type type)
        {
            var command = CreateOperation(group, type);
            if (!command.CanExecute(out var reason)) throw new InvalidOperationException(reason);
            var index = group.Tracks.Count; command.Execute(); return group.Tracks[index];
        }
        /// <summary>向轨道添加片段。</summary>
        public ActionClip AddClip(ActionTrack track, Type type, float time)
        {
            var command = CreateOperation(track, type, time);
            if (!command.CanExecute(out var reason)) throw new InvalidOperationException(reason);
            var before = track.Clips.ToArray(); command.Execute(); return track.Clips.Except(before).Single();
        }
        /// <summary>构造用于删除节点的操作。</summary>
        public EditOperation DeleteOperation(params IDirectable[] items) => new EditOperation(session, "Delete timeline items",
            () => StructureRules.DeletionError(session.Sequence, items),
            () => { foreach (var item in items.Distinct()) DeleteCore(item); });
        /// <summary>说明指定位置为何不允许移动。</summary>
        public string MoveError(ActionContainer source, ActionGroup targetGroup, int insertionBoundary, long version)
        {
            if (session.Version != version) return "文档版本已改变，请重新拖动。";
            if (session.IsEditing) return "另一项编辑尚未完成。";
            return StructureRules.MoveError(session.Sequence, source, targetGroup, insertionBoundary);
        }
        /// <summary>准备节点移动操作。</summary>
        public EditOperation MoveOperation(ActionContainer source, ActionGroup targetGroup, int insertionBoundary)
        {
            var version = session.Version;
            return new EditOperation(session, "Move timeline structure",
                () => session.Version != version ? "文档版本已改变。" : StructureRules.MoveError(session.Sequence, source, targetGroup, insertionBoundary),
                () => StructureRules.Move(session.Sequence, source, targetGroup, insertionBoundary));
        }
        /// <summary>释放前重新校验版本，原位不创建事务，也不触发图替换通知。</summary>
        public bool Move(ActionContainer source, ActionGroup targetGroup, int insertionBoundary, long version)
        {
            var error = MoveError(source, targetGroup, insertionBoundary, version);
            if (error != null) throw new InvalidOperationException(error);
            if (StructureRules.IsMoveNoOp(session.Sequence, source, targetGroup, insertionBoundary)) return false;
            MoveOperation(source, targetGroup, insertionBoundary).Execute();
            return true;
        }
        /// <summary>删除当前选择中允许删除的节点。</summary>
        public void DeleteSelection()
        {
            DeleteOperation(selection()).Execute();
        }

        /// <summary>调整轨道所属位置。</summary>
        public void MoveTrack(ActionTrack track, ActionGroup targetGroup, int insertionBoundary)
        {
            var operation = MoveOperation(track, targetGroup, insertionBoundary);
            if (!operation.CanExecute(out var reason)) throw new InvalidOperationException(reason);
            if (StructureRules.IsMoveNoOp(session.Sequence, track, targetGroup, insertionBoundary)) return;
            operation.Execute();
        }
    }

}
