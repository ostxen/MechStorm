using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Model;

namespace ActionSequenceEditor.Presentation
{
    /// <summary>属性视图的字段描述、路径与作者提交入口，不持有原生控件。</summary>
    public sealed class PropertyPresenter
    {
        /// <summary>提供当前对象所需的编辑操作。</summary>
        private readonly PropertyEditing editing;
        /// <summary>修改节点基本状态的服务。</summary>
        private readonly NodeEditing nodes;
        /// <summary>片段集合或其编辑入口。</summary>
        private readonly ClipEditing clips;
        /// <summary>当前编辑器偏好设置。</summary>
        private readonly Func<EditorSettings> settings;
        /// <summary>当前选中的节点。</summary>
        private readonly SelectionState selection;
        /// <summary>尚未正式提交的编辑内容。</summary>
        private PropertyDraft draft;
        /// <summary>区分不同面板签发的字段标识。</summary>
        private readonly object fieldIssuer = new object();
        /// <summary>从字段标识定位可编辑的属性路径。</summary>
        private readonly Dictionary<PropertyFieldId, PropertyPath> inputPaths = new Dictionary<PropertyFieldId, PropertyPath>();
        /// <summary>已分配的字段输入标识。</summary>
        private readonly Dictionary<PropertyPath, PropertyFieldId> inputIds = new Dictionary<PropertyPath, PropertyFieldId>();
        /// <summary>字段输入使用的反射描述。</summary>
        private readonly Dictionary<PropertyFieldId, FieldDescriptor> inputDescriptions = new Dictionary<PropertyFieldId, FieldDescriptor>();
        /// <summary>各字段输入的声明类型。</summary>
        private readonly Dictionary<PropertyFieldId, Type> inputTypes = new Dictionary<PropertyFieldId, Type>();
        /// <summary>视图跨刷新维持状态的键。</summary>
        private readonly Dictionary<PropertyPath, object> viewKeys = new Dictionary<PropertyPath, object>();
        /// <summary>这些输入所属的序列。</summary>
        private ActionSequence inputSequence;
        /// <summary>输入绑定时的文档版本、选择版本和标识代次。</summary>
        private long inputSequenceVersion = -1, inputSelectionVersion = -1, inputGeneration;
        /// <summary>用提供当前对象所需的编辑操作和修改节点基本状态的服务初始化 PropertyPresenter。</summary>
        public PropertyPresenter(PropertyEditing editing, NodeEditing nodes, ClipEditing clips, Func<EditorSettings> settings, SelectionState selection = null)
        {
            this.editing = editing ?? throw new ArgumentNullException(nameof(editing));
            this.nodes = nodes ?? throw new ArgumentNullException(nameof(nodes));
            this.clips = clips ?? throw new ArgumentNullException(nameof(clips));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.selection = selection;
        }
        /// <summary>供界面显示的标题。</summary>
        private string Title(object value) => value == null ? string.Empty
            : value.GetType().GetCustomAttribute<NameAttribute>(true)?.name ?? value.GetType().Name;
        /// <summary>显示给用户的类型说明。</summary>
        private string Description(object value) => value?.GetType().GetCustomAttribute<DescriptionAttribute>(true)?.description;
        /// <summary>当前序列的总时长（秒）。</summary>
        public float SequenceLength => editing.Sequence?.Length ?? 0;
        /// <summary>目标是否禁止编辑。</summary>
        private bool Locked(object value) => value is IDirectable item && item.IsLocked;
        /// <summary>当前窗口的设置入口。</summary>
        public EditorSettings Settings => settings();

        /// <summary>正式界面从当前文档/选择捕获，不把目标图传给调用方。</summary>
        public IReadOnlyList<PropertyInputState> CaptureSequenceInputs() => CaptureInputs(editing.Sequence);
        /// <summary>生成当前选中对象的字段状态。</summary>
        public IReadOnlyList<PropertyInputState> CaptureSelectionInputs() => CaptureInputs(selection?.First);
        /// <summary>读取序列本身的属性面板状态。</summary>
        public PropertyTargetState CaptureSequenceTarget() => CaptureTarget(editing.Sequence);
        /// <summary>读取所选节点的属性面板状态。</summary>
        public PropertyTargetState CaptureSelectionTarget() => CaptureTarget(selection?.First);
        /// <summary>为指定目标生成面板状态。</summary>
        public PropertyTargetState CaptureTarget(object owner)
        {
            SynchronizeInputs();
            if (owner == null) return null;
            var path = Path(owner);
            if (!inputIds.TryGetValue(path, out var id))
            {
                id = new PropertyFieldId(fieldIssuer, inputGeneration, inputPaths.Count, ViewKey(path));
                inputIds.Add(path, id); inputPaths.Add(id, path);
            }
            return new PropertyTargetState(id, owner.GetType(), Title(owner), Description(owner),
                (owner as IDirectable)?.Name, Locked(owner), owner is ActionGroup || owner is ActionTrack,
                owner is ActionClip clip ? ClipState(clip) : null, CaptureInputs(owner, path, 0));
        }
        /// <summary>收集可在面板上展示的字段。</summary>
        public IReadOnlyList<PropertyInputState> CaptureInputs(object owner)
        {
            SynchronizeInputs();
            return owner == null ? Array.Empty<PropertyInputState>() : CaptureInputs(owner, Path(owner), 0);
        }
        /// <summary>收集可在面板上展示的字段。</summary>
        private PropertyInputState[] CaptureInputs(object owner, PropertyPath path, int depth) => depth > 6
            ? Array.Empty<PropertyInputState>()
            : Fields(owner).Select(d => CaptureInput(path.Field(d.Field), d.Field.FieldType,
                d.Field.Name, d.Label ?? d.Field.Name, d, depth)).ToArray();
        /// <summary>为一个字段创建输入状态。</summary>
        private PropertyInputState CaptureInput(PropertyPath path, Type type, string name, string label,
            FieldDescriptor description, int depth)
        {
            if (!inputIds.TryGetValue(path, out var id))
            {
                id = new PropertyFieldId(fieldIssuer, inputGeneration, inputPaths.Count, ViewKey(path));
                inputIds.Add(path, id); inputPaths.Add(id, path);
            }
            inputTypes[id] = type;
            if (description != null) inputDescriptions[id] = description;
            var value = path.Read();
            var children = Array.Empty<PropertyInputState>();
            object display = null;
            if (value is IList list)
            {
                if (depth <= 6)
                {
                    var elementType = type.IsArray ? type.GetElementType() : type.GetGenericArguments()[0];
                    children = Enumerable.Range(0, list.Count).Select(index => CaptureInput(path.Element(index),
                        elementType, index.ToString(), "Element " + index, null, depth + 1)).ToArray();
                }
            }
            else if (value != null)
            {
                var actual = value.GetType();
                if (actual.IsPrimitive || actual.IsEnum || value is string || value is decimal
                    || value is UnityEngine.Object || value is UnityEngine.Vector2 || value is UnityEngine.Vector3
                    || value is UnityEngine.Vector4 || value is UnityEngine.Vector2Int || value is UnityEngine.Vector3Int
                    || value is UnityEngine.Color || value is UnityEngine.Rect || value is UnityEngine.RectInt
                    || value is UnityEngine.Bounds || value is UnityEngine.BoundsInt || value is UnityEngine.AnimationCurve)
                    display = CopyDisplayValue(value);
                else children = CaptureInputs(value, path, depth + 1);
            }
            var options = description == null ? Array.Empty<string>() : description.Constants.Select(field =>
                field.GetCustomAttribute<MenuNameAttribute>()?.showName ?? field.Name).ToArray();
            return new PropertyInputState(id, name, label, type, display, value == null, path.IsMixed, description,
                options, description?.OptionIndex(value) ?? -1, children);
        }
        /// <summary>文档或选择改变时更新字段绑定。</summary>
        private void SynchronizeInputs()
        {
            var selected = selection?.Version ?? 0;
            if (inputSequenceVersion == editing.Version && inputSelectionVersion == selected) return;
            if (!ReferenceEquals(inputSequence, editing.Sequence) || inputSelectionVersion != selected) viewKeys.Clear();
            inputSequence = editing.Sequence;
            inputSequenceVersion = editing.Version; inputSelectionVersion = selected; inputGeneration++;
            inputPaths.Clear(); inputIds.Clear();
            inputDescriptions.Clear(); inputTypes.Clear();
        }
        /// <summary>视图用于识别同一输入的稳定标识。</summary>
        private object ViewKey(PropertyPath path)
        {
            if (!viewKeys.TryGetValue(path, out var key)) viewKeys[path] = key = new object();
            return key;
        }
        /// <summary>把输入标识还原为当前可编辑路径。</summary>
        private PropertyPath ResolveInput(PropertyFieldId id)
        {
            SynchronizeInputs();
            if (!ReferenceEquals(id.Issuer, fieldIssuer) || id.Generation != inputGeneration
                || !inputPaths.TryGetValue(id, out var path))
                throw new InvalidOperationException("属性字段已失效，请刷新属性界面。");
            path.ValidateOwner();
            return path;
        }
        /// <summary>写入指定内容。</summary>
        public void Write(PropertyFieldId id, object value)
        {
            var path = ResolveInput(id);
            if (!inputTypes.ContainsKey(id)) throw new InvalidOperationException("不能替换属性目标。");
            Write(path, value);
        }
        /// <summary>修改显示名称。</summary>
        public void Rename(PropertyFieldId id, string value) => Rename(ResolveInput(id).Read() as IDirectable, value);
        /// <summary>修改片段的起止时间。</summary>
        public void Timing(PropertyFieldId id, float start, float end)
        {
            var clip = ResolveInput(id).Read() as ActionClip;
            if (clip == null) throw new InvalidOperationException("时间编辑目标已失效。");
            Timing(clip, start, end);
        }
        /// <summary>源资源长度不按编辑器吸附间隔取整。</summary>
        public bool MatchSourceLength(PropertyFieldId id, float length)
        {
            var clip = ResolveInput(id).Read() as ActionClip;
            return clip != null && clips.MatchSourceLength(clip, length);
        }
        /// <summary>调整片段的淡入和淡出。</summary>
        public void Blend(PropertyFieldId id, bool incoming, float value)
        {
            var clip = ResolveInput(id).Read() as ActionClip;
            if (clip == null) throw new InvalidOperationException("混合编辑目标已失效。");
            Blend(clip, incoming, value);
        }
        /// <summary>检查输入目标是否仍可编辑。</summary>
        public bool CanInput(PropertyFieldId id)
        {
            try { return CanInput(ResolveInput(id)); }
            catch (InvalidOperationException) { return false; }
        }
        /// <summary>开始暂存一次连续字段输入。</summary>
        public PropertyDraft BeginDraft(PropertyFieldId id)
        {
            var path = ResolveInput(id);
            var type = inputTypes[id];
            if (type != typeof(string) && type != typeof(int) && type != typeof(float))
                throw new InvalidOperationException("该字段不支持延迟文本输入。");
            var input = BeginDraft(path);
            input.FieldId = id;
            return input;
        }
        /// <summary>在集合末尾添加元素。</summary>
        public void Append(PropertyFieldId id) => Append(ResolveInput(id), inputTypes[id]);
        /// <summary>移除指定项。</summary>
        public void Remove(PropertyFieldId id, int index) => Remove(ResolveInput(id), inputTypes[id], index);
        /// <summary>创建空字段或集合元素的初值。</summary>
        public void CreateValue(PropertyFieldId id)
        {
            var path = ResolveInput(id);
            Write(path, CreateElement(inputTypes[id]));
        }
        /// <summary>把选项映射为字段实际值。</summary>
        public void SelectOption(PropertyFieldId id, int index)
        {
            var path = ResolveInput(id);
            if (!inputDescriptions.TryGetValue(id, out var description)
                || index < 0 || index >= description.Constants.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            // 声明解析留在Presenter，不向扩展交付反射成员。
            Write(path, description.Constants[index].GetRawConstantValue());
        }
        /// <summary>业务有效性与存储结构分开：有限但无效的参数仍可定位并通过普通事务修正。</summary>
        public IReadOnlyList<PropertyIssueState> CaptureIssues() => editing.Sequence == null
            ? Array.Empty<PropertyIssueState>()
            : editing.Sequence.directables.Select((item, key) => (item, key))
                .Where(entry => entry.item is ActionClip clip && !clip.IsValid)
                .Select(entry => new PropertyIssueState(entry.key, editing.Version, "检查片段参数：" + entry.item.Name)).ToArray();
        /// <summary>定位属性面板指出的问题。</summary>
        public void SelectIssue(PropertyIssueState issue)
        {
            if (issue.Version != editing.Version || editing.Sequence == null || issue.Key < 0
                || issue.Key >= editing.Sequence.directables.Count)
                throw new InvalidOperationException("诊断目标已改变，请刷新列表。");
            var item = editing.Sequence.directables[issue.Key] as ActionClip;
            if (item == null || item.IsValid) throw new InvalidOperationException("诊断已失效，请刷新列表。");
            CancelDraft();
            selection?.Set(new IDirectable[] { item }, false);
        }
        /// <summary>路径绑定创建时的选择代次，不让已移除的控件继续编辑旧选择。</summary>
        private PropertyPath Path(object owner)
        {
            if (selection == null || !selection.Contains(owner as IDirectable)) return new PropertyPath(editing, owner);
            var version = selection.Version;
            return new PropertyPath(editing, owner, selection.Items.Where(item => item.GetType() == owner.GetType()).Cast<object>(),
                () => selection.Version == version);
        }
        /// <summary>供属性面板展示的字段集合。</summary>
        private IReadOnlyList<FieldDescriptor> Fields(object owner) => FieldDescriptor.For(owner.GetType())
            .Where(d => !d.Field.IsInitOnly && d.Visible(owner)).OrderBy(d => d.Field.DeclaringType == d.Field.ReflectedType ? 1 : 0).ToArray();
        /// <summary>曲线控件可以原位修改，显示副本必须与作者对象分离。</summary>
        private static object CopyDisplayValue(object value) => value is UnityEngine.AnimationCurve curve
            ? new UnityEngine.AnimationCurve(curve.keys) { preWrapMode = curve.preWrapMode, postWrapMode = curve.postWrapMode }
            : value;
        /// <summary>创建集合的新元素。</summary>
        private object CreateElement(Type type) => editing.CreateElement(type);
        /// <summary>写入指定内容。</summary>
        private void Write(PropertyPath path, object value)
        {
            RequireAvailableEdit();
            path.Transform(_ => editing.CopyValue(value));
        }
        /// <summary>检查输入目标是否仍可编辑。</summary>
        private bool CanInput(PropertyPath path) => path.CanEdit && !editing.IsEditing;

        /// <summary>同一窗口只保留当前焦点字段；另一窗口的修改不能被旧草稿覆盖。</summary>
        private PropertyDraft BeginDraft(PropertyPath path)
        {
            RequireAvailableEdit();
            path.ValidateOwner();
            if (draft != null && (draft.Version != editing.Version || !draft.Path.CanEdit)) CancelDraft();
            if (draft != null && draft.Path.SameLocation(path)) return draft;
            CancelDraft();
            return draft = new PropertyDraft(path, editing.Version);
        }
        /// <summary>预览尚未提交的输入值。</summary>
        public void PreviewDraft(PropertyDraft input, object value)
        {
            RequireDraft(input);
            input.Value = value;
        }
        /// <summary>确认字段草稿并写回文档。</summary>
        public void CommitDraft(PropertyDraft input, object value)
        {
            RequireDraft(input);
            if (editing.IsEditing) throw new InvalidOperationException("请先完成当前编辑。");
            try
            {
                input.Path.ValidateOwner();
                if (input.Version != editing.Version || !input.Originals.SequenceEqual(input.Path.ReadValues()))
                    throw new InvalidOperationException("属性已被其他操作修改，请重新输入。");
            }
            catch
            {
                // 已失效的路径不能继续占用输入；取消不影响其他窗口的作者事务。
                CancelDraft(input);
                throw;
            }
            input.Value = value;
            // 先清输入所有权，提交通知即使同步重建控件也不会二次提交。
            CancelDraft(input);
            if (input.Originals.Any(original => !Equals(original, value))) Write(input.Path, value);
        }
        /// <summary>取消未提交的字段输入。</summary>
        public void CancelDraft(PropertyDraft input = null)
        {
            if (input != null && !ReferenceEquals(input, draft)) return;
            if (draft != null) draft.Active = false;
            draft = null;
        }
        /// <summary>确认草稿仍与当前输入匹配。</summary>
        private void RequireDraft(PropertyDraft input)
        {
            if (input == null || !input.Active || !ReferenceEquals(input, draft))
                throw new InvalidOperationException("属性输入已取消或失去焦点。");
            if (input.FieldId.HasValue)
            {
                try { ResolveInput(input.FieldId.Value); }
                catch { CancelDraft(input); throw; }
            }
        }
        /// <summary>在集合末尾添加元素。</summary>
        private void Append(PropertyPath path, Type collectionType)
        {
            RequireAvailableEdit();
            var elementType = collectionType.IsArray ? collectionType.GetElementType() : collectionType.GetGenericArguments()[0];
            // 列表操作会原地修改容器；候选必须脱离作者图，不能早于事务改动快照基线。
            path.Transform(current => CollectionEditing.Append(collectionType, (IList)editing.CopyValue(current), CreateElement(elementType)));
        }
        /// <summary>移除指定项。</summary>
        private void Remove(PropertyPath path, Type collectionType, int index)
        {
            RequireAvailableEdit();
            // 整批候选预检成功前不触碰任何原列表，后续目标越界也不会留下半次删除。
            path.Transform(current => CollectionEditing.Remove(collectionType, (IList)editing.CopyValue(current), index));
        }
        /// <summary>确认可以开始新的属性编辑。</summary>
        private void RequireAvailableEdit()
        {
            if (editing.IsEditing) throw new InvalidOperationException("请先完成当前编辑。");
        }
        /// <summary>修改显示名称。</summary>
        private void Rename(IDirectable item, string value)
        {
            RequireAvailableEdit();
            nodes.Rename(item, value);
        }

        /// <summary>父级溢出、邻居边界与混合能力只在共享显示层解释一次。</summary>
        private ClipPropertyState ClipState(ActionClip clip)
        {
            var parentStart = clip.Parent?.StartTime ?? 0;
            var parentEnd = clip.Parent?.EndTime ?? clip.EndTime;
            var bounds = ClipTimingRules.NeighborBounds(clip, clip.GetPreviousSibling(), clip.GetNextSibling(), true);
            var warning = clip.StartTime > parentEnd || clip.EndTime < parentStart ? ClipPropertyWarning.Outside
                : clip.EndTime > parentEnd ? ClipPropertyWarning.EndAfterParent
                : clip.StartTime < parentStart ? ClipPropertyWarning.StartBeforeParent : ClipPropertyWarning.None;
            return new ClipPropertyState(
                valid: clip.IsValid, scalable: clip.CanScale(),
                showRange: clip.StartTime >= parentStart && clip.EndTime <= parentEnd && bounds.y > bounds.x,
                start: clip.StartTime, end: clip.EndTime,
                minimum: bounds.x, maximum: bounds.y, pointMaximum: Math.Max(0, parentEnd),
                blendInEnabled: clip.Length > 0 && clip.CanBlendIn(), blendOutEnabled: clip.Length > 0 && clip.CanBlendOut(),
                blendIn: clip.BlendIn, blendOut: clip.BlendOut,
                blendInMaximum: Math.Max(0, clip.Length - clip.BlendOut), blendOutMaximum: Math.Max(0, clip.Length - clip.BlendIn),
                warning: warning);
        }

        /// <summary>修改片段的起止时间。</summary>
        private void Timing(ActionClip clip, float start, float end) => clips.SetTiming(clip, start, end, Settings.SnapInterval);
        /// <summary>调整片段的淡入和淡出。</summary>
        private void Blend(ActionClip clip, bool incoming, float value) => clips.SetBlend(clip, incoming, value);
    }
}
