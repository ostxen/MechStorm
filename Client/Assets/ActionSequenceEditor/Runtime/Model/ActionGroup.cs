using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ActionSequenceEditor.Model
{
    /// <summary>保存一组有序轨道及其作者状态，不允许嵌套分组。</summary>
    [Name("Default Group")]
    [Serializable]
    public class ActionGroup : ActionContainer, IDirectable
    {
        /// <summary>显示给用户的名称。</summary>
        [SerializeField] [HideInInspector] private string name;
        /// <summary>分组直接包含的轨道。</summary>
        [SerializeField] private List<ActionTrack> tracks = new();
        /// <summary>判断目标当前是否启用。</summary>
        [SerializeField] [HideInInspector] private bool active = true;
        /// <summary>当前节点的锁定标记。</summary>
        [SerializeField] [HideInInspector] private bool isLocked;

        /// <summary>关联场景对象的标识。</summary>
        public int ActorId;

        /// <summary>分组包含的轨道。</summary>
        public List<ActionTrack> Tracks
        {
            get => tracks;
            set => tracks = value;
        }

        /// <summary>所属序列的根节点。</summary>
        public IDirector Root { get; private set; }
        /// <summary>层级中的直接父节点。</summary>
        IDirectable IDirectable.Parent => null;

        /// <summary>当前节点的直接子项。</summary>
        IEnumerable<IDirectable> IDirectable.Children => Tracks;
        /// <summary>与节点绑定的场景对象。</summary>
        private GameObject _actor;

        /// <summary>此节点关联的场景对象。</summary>
        [HideInInspector]
        public GameObject Actor
        {
            get { return _actor; }
            set
            {
                _actor = value;
            }
        }

        /// <summary>以整数表示的起始时间。</summary>
        public int StartTimeInt => 0;
        /// <summary>以整数表示的结束时间。</summary>
        public int EndTimeInt => 0;

        /// <summary>节点在序列中的开始时间（秒）。</summary>
        float IDirectable.StartTime => 0;

        /// <summary>节点在序列中的结束时间（秒）。</summary>
        float IDirectable.EndTime => Root.Length;

        /// <summary>片段淡入时长（秒）。</summary>
        public float BlendIn
        {
            get => 0;
            set { }
        }

        /// <summary>片段淡出时长（秒）。</summary>
        public float BlendOut
        {
            get => 0;
            set { }
        }

        /// <summary>是否允许与相邻片段交叉混合。</summary>
        bool IDirectable.CanCrossBlend => false;

        /// <summary>展示或查找时使用的名称。</summary>
        public string Name
        {
            get => name;
            set => name = value;
        }

        /// <summary>当前对象是否启用或事务是否仍有效。</summary>
        public bool IsActive
        {
            get => active;
            set
            {
                if (active == value) return;
                active = value;
                if (Root != null) Root?.Validate();
            }
        }

        /// <summary>节点是否禁止编辑。</summary>
        public bool IsLocked
        {
            get => isLocked;
            set => isLocked = value;
        }


        /// <summary>校验当前对象并恢复必要的关联。</summary>
        public void Validate(IDirector _root, IDirectable _parent)
        {
            Root = _root;
        }

        /// <summary>建立对象间的关联和初始状态。</summary>
        public bool Initialize()
        {
            return true;
        }

        /// <summary>在序列化前同步需要保存的数据。</summary>
        public virtual void OnBeforeSerialize()
        {
        }

        /// <summary>在反序列化后恢复运行所需的数据。</summary>
        public virtual void OnAfterDeserialize()
        {
        }


        /// <summary>判断是否允许添加指定轨道。</summary>
        public bool CanAddTrack(ActionTrack track)
        {
            return track != null && CanAddTrackOfType(track.GetType());
        }

        /// <summary>判断目标轨道类型能否挂到当前分组。</summary>
        public bool CanAddTrackOfType(Type type)
        {
            return StructureRules.AttachmentError(this, type) == null;
        }

        /// <summary>向容器添加轨道。</summary>
        public T AddTrack<T>(string _name = null) where T : ActionTrack
        {
            return (T)AddTrack(typeof(T), _name);
        }

        /// <summary>向容器添加轨道。</summary>
        public ActionTrack AddTrack(Type type, string _name = null)
        {
            var error = StructureRules.AttachmentError(this, type);
            if (error != null) throw new InvalidOperationException(error);
            var newTrack = Activator.CreateInstance(type);
            if (newTrack is ActionTrack track)
            {
                track.Name = type.Name;
                Tracks.Add(track);

                Root?.Validate();

                return track;
            }

            return null;
        }

        /// <summary>在指定层级位置插入轨道。</summary>
        public int InsertTrack<T>(T track, int index) where T : ActionTrack
        {
            if (tracks.Contains(track))
            {
                DeleteTrack(track);
            }

            if (index >= tracks.Count)
            {
                index = tracks.Count;
                tracks.Add(track);
            }
            else
            {
                if (index < 0) index = 0;
                tracks.Insert(index, track);
            }

            Root?.Validate();
            return index;
        }

        /// <summary>从分组中移除轨道。</summary>
        public void DeleteTrack(ActionTrack track)
        {
            Tracks.Remove(track);

            Root?.Validate();
        }

        /// <summary>取得轨道在分组中的位置。</summary>
        public int GetTrackIndex(ActionTrack track)
        {
            return tracks.FindIndex(t => t == track);
        }
    }
}