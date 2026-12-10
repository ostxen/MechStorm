using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;

namespace ActionSequenceEditor.Model
{
    /// <summary>保存作者结构和播放范围，并重建非持久化的所属关系。</summary>
    [Serializable]
    public abstract class ActionSequence : IDirector
    {
        /// <summary>按时间轴显示顺序保存根层的分组和轨道。</summary>
        [SerializeField] private List<ActionContainer> rootContainers = new();
        /// <summary>序列最外层的分组和轨道。</summary>
        public IReadOnlyList<ActionContainer> RootContainers => rootContainers == null
            ? throw new InvalidDataException("$.rootContainers: 根结构不能为空。") : rootContainers.AsReadOnly();
        /// <summary>遍历序列中的全部轨道。</summary>
        public IEnumerable<ActionTrack> AllTracks => rootContainers.SelectMany(item => item is ActionGroup group
            ? group.Tracks : new[] { (ActionTrack)item }.AsEnumerable());
        /// <summary>序列或片段的时长（秒）。</summary>
        [SerializeField] private float length = 5f;

        /// <summary>范围播放的起始时间（秒）。</summary>
        [SerializeField] private float rangeMin;
        /// <summary>范围播放的结束时间（秒）。</summary>
        [SerializeField] private float rangeMax = 5f;

        /// <summary>初始化 ActionSequence 所需的状态。</summary>
        public ActionSequence()
        {
            Init();
        }


        /// <summary>已建立父子关系的时间轴节点。</summary>
        public List<IDirectable> directables { get; private set; }

        /// <summary>时间轴上的时长（秒）。</summary>
        public float Length
        {
            get => length;
            set => length = Mathf.Max(value, 0.1f);
        }

        /// <summary>播放区间起点（秒）。</summary>
        public float RangeMin
        {
            get => rangeMin;
            set
            {
                rangeMin = value;
                if (rangeMin < 0) rangeMin = 0;
            }
        }

        /// <summary>播放区间终点（秒）。</summary>
        public float RangeMax
        {
            get => rangeMax;
            set
            {
                rangeMax = value;
                rangeMax = Mathf.Max(rangeMax, rangeMin + 0.001f);
            }
        }


        /// <summary>根据现有节点更新时间边界。</summary>
        public void UpdateMaxTime()
        {
            var t = 0f;
            foreach (var track in AllTracks)
            {
                if (!track.IsActive) continue;
                foreach (var clip in track.Clips)
                    if (clip.EndTime > t) t = clip.EndTime;
            }

            Length = t;
        }

        /// <summary>从序列移除指定分组。</summary>
        public void DeleteGroup(ActionGroup group)
        {
            rootContainers.Remove(group);
            Validate();
        }

        /// <summary>根级插入允许组和轨道任意交错，所属关系在编辑完成后统一重建。</summary>
        public void InsertRootContainer(int index, ActionContainer container)
        {
            if (container == null) throw new ArgumentNullException(nameof(container));
            rootContainers.Insert(index, container);
        }

        /// <summary>向根层级添加分组或轨道。</summary>
        public void AddRootContainer(ActionContainer container) => InsertRootContainer(rootContainers.Count, container);
        /// <summary>从根层级移除指定节点。</summary>
        public bool RemoveRootContainer(ActionContainer container) => rootContainers.Remove(container);
        /// <summary>清空根层级的所有节点。</summary>
        public void ClearRootContainers() => rootContainers.Clear();

        /// <summary>校验当前对象并恢复必要的关联。</summary>
        public void Validate()
        {
            directables = new List<IDirectable>();
            if (rootContainers == null) throw new InvalidDataException("根结构不能为空。");
            var seen = new HashSet<IDirectable>();
            foreach (var item in rootContainers.AsEnumerable().Reverse())
            {
                if (item is ActionGroup group)
                {
                    Bind(group, null);
                    if (group.Tracks == null) throw new InvalidDataException("组轨道集合不能为空。");
                    foreach (var track in group.Tracks.AsEnumerable().Reverse()) BindTrack(track, group);
                }
                else if (item is ActionTrack track) BindTrack(track, null);
                else throw new InvalidDataException("根项只能是分组或轨道。");
            }

            foreach (var item in directables) item.OnAfterDeserialize();
            UpdateMaxTime();

            void Bind(IDirectable node, IDirectable parent)
            {
                if (node == null || !seen.Add(node)) throw new InvalidDataException("结构包含空项或重复所有权。");
                node.Validate(this, parent);
                directables.Add(node);
            }
            void BindTrack(ActionTrack track, ActionGroup parent)
            {
                Bind(track, parent);
                if (track.Clips == null) throw new InvalidDataException("片段集合不能为空。");
                foreach (var clip in track.Clips) Bind(clip, track);
            }
        }

        /// <summary>向序列添加分组。</summary>
        public ActionGroup AddGroup(Type type)
        {
            if (!typeof(ActionGroup).IsAssignableFrom(type)) return null;
            var error = StructureRules.AttachmentError(this, type);
            if (error != null) throw new InvalidOperationException(error);
            var newGroup = Activator.CreateInstance(type) as ActionGroup;
            if (newGroup != null)
            {
                newGroup.Name = "New Group";
                AddRootContainer(newGroup);
                Validate();
            }

            return newGroup;
        }

        /// <summary>向序列添加分组。</summary>
        public T AddGroup<T>(string name = "") where T : ActionGroup, new()
        {
            var error = StructureRules.AttachmentError(this, typeof(T));
            if (error != null) throw new InvalidOperationException(error);
            var newGroup = new T();
            if (string.IsNullOrEmpty(name))
            {
                name = newGroup.GetType().Name;
            }

            newGroup.Name = name;
            AddRootContainer(newGroup);
            Validate();
            return newGroup;
        }


        /// <summary>初始化此对象所需的状态。</summary>
        public void Init()
        {
            Validate();
        }

        /// <summary>在序列化前同步需要保存的数据。</summary>
        public void OnBeforeSerialize()
        {
            if (directables != null)
                foreach (var d in directables)
                    d.OnBeforeSerialize();

        }

        /// <summary>在反序列化后恢复运行所需的数据。</summary>
        public void OnAfterDeserialize()
        {
        }
    }
}