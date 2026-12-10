using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ActionSequenceEditor.Model
{
    /// <summary>保存有序片段及作者状态，可直接归文档或归分组。</summary>
    [Serializable]
    [Attachable(typeof(ActionGroup))]
    public abstract class ActionTrack : ActionContainer, IDirectable
    {
        /// <summary>轨道包含的片段。</summary>
        [SerializeField] private List<ActionClip> actionClips = new();

        /// <summary>显示给用户的名称。</summary>
        [SerializeField] [HideInInspector] private string name;
        /// <summary>判断目标当前是否启用。</summary>
        [SerializeField] [HideInInspector] private bool active = true;
        /// <summary>当前节点的锁定标记。</summary>
        [SerializeField] [HideInInspector] private bool isLocked;
        /// <summary>节点在时间轴上的颜色。</summary>
        [SerializeField] private Color color = Color.white;

        /// <summary>用于绘制节点的颜色。</summary>
        public Color Color => color.a > 0.1f ? color : Color.white;


        /// <summary>轨道的附加说明。</summary>
        public virtual string info => string.Empty;

        /// <summary>当前轨道或快照中的片段。</summary>
        public List<ActionClip> Clips
        {
            get => actionClips;
            set => actionClips = value;
        }


        /// <summary>在序列化前同步需要保存的数据。</summary>
        public virtual void OnBeforeSerialize()
        {
        }

        /// <summary>在反序列化后恢复运行所需的数据。</summary>
        public virtual void OnAfterDeserialize()
        {
        }

        /// <summary>属性路径的起始对象。</summary>
        private IDirector root;
        /// <summary>所属序列的根节点。</summary>
        public IDirector Root => Parent?.Root ?? root;
        /// <summary>层级中的直接父节点。</summary>
        public IDirectable Parent { get; private set; }

        /// <summary>轨道所属的分组。</summary>
        public ActionGroup Group => Parent as ActionGroup;
        
        /// <summary>展示或查找时使用的名称。</summary>
        public string Name
        {
            get => name;
            set => name = value;
        }

        /// <summary>当前节点的直接子项。</summary>
        IEnumerable<IDirectable> IDirectable.Children => Clips;

        /// <summary>此节点关联的场景对象。</summary>
        public GameObject Actor => Parent?.Actor;

        /// <summary>当前对象是否启用或事务是否仍有效。</summary>
        public virtual bool IsActive
        {
            get => (Parent == null || Parent.IsActive) && active;
            set
            {
                if (active != value)
                {
                    active = value;
                    if (Root != null) Root.Validate();
                }
            }
        }

        /// <summary>节点是否禁止编辑。</summary>
        public virtual bool IsLocked
        {
            get => isLocked || Parent?.IsLocked == true;
            set => isLocked = value;
        }


        /// <summary>以整数表示的起始时间。</summary>
        public int StartTimeInt => 0;
        /// <summary>以整数表示的结束时间。</summary>
        public int EndTimeInt => 0;

        /// <summary>节点在序列中的开始时间（秒）。</summary>
        public virtual float StartTime
        {
            get => Parent?.StartTime ?? 0;
            set { }
        }


        /// <summary>节点在序列中的结束时间（秒）。</summary>
        public virtual float EndTime
        {
            get => Parent?.EndTime ?? Root?.Length ?? 0;
            set { }
        }

        /// <summary>片段淡入时长（秒）。</summary>
        public virtual float BlendIn
        {
            get => 0f;
            set { }
        }


        /// <summary>片段淡出时长（秒）。</summary>
        public virtual float BlendOut
        {
            get => 0f;
            set { }
        }

        /// <summary>是否允许与相邻片段交叉混合。</summary>
        public bool CanCrossBlend => false;

        /// <summary>建立对象间的关联和初始状态。</summary>
        public bool Initialize()
        {
            return true;
        }

        /// <summary>校验当前对象并恢复必要的关联。</summary>
        public void Validate(IDirector root, IDirectable parent)
        {
            this.root = root;
            Parent = parent;
            OnAfterValidate();
        }

        /// <summary>轨道创建时执行的初始化钩子。</summary>
        protected virtual void OnCreate()
        {
        }

        /// <summary>完成校验后供派生轨道使用的钩子。</summary>
        protected virtual void OnAfterValidate()
        {
        }


        /// <summary>完成新节点创建后的初始化。</summary>
        public void PostCreate(IDirectable parent)
        {
            Parent = parent;
            OnCreate();
        }


        /// <summary>向轨道添加片段。</summary>
        public T AddClip<T>(float time) where T : ActionClip
        {
            return (T)AddClip(typeof(T), time);
        }

        /// <summary>向轨道添加片段。</summary>
        public ActionClip AddClip(Type type, float time)
        {
            var error = StructureRules.AttachmentError(this, type);
            if (error != null) throw new InvalidOperationException(error);
            if (float.IsNaN(time) || float.IsInfinity(time) || time < 0) throw new ArgumentOutOfRangeException(nameof(time));
            var categoryAttribute =
                type.GetCustomAttributes(typeof(CategoryAttribute), true).FirstOrDefault() as CategoryAttribute;
            if (categoryAttribute != null && Clips.Count == 0) Name = categoryAttribute.category + " Track";

            var newClip = Activator.CreateInstance(type) as ActionClip;


            if (newClip != null)
            {

                newClip.StartTime = time;
                newClip.Name = type.Name;
                Clips.Add(newClip);
                newClip.PostCreate(this);

                var nextClip = Clips.FirstOrDefault(a => a.StartTime > newClip.StartTime);
                if (nextClip != null) newClip.EndTime = Mathf.Min(newClip.EndTime, nextClip.StartTime);

                Root.Validate();
            }

            return newClip;
        }

        /// <summary>向轨道添加片段。</summary>
        public ActionClip AddClip(ActionClip clip)
        {
            if (clip != null)
            {
                var error = StructureRules.AttachmentError(this, clip.GetType(), clip);
                if (error != null) throw new InvalidOperationException(error);
            }
            if (clip != null && clip.FitsSiblingTiming(this, clip.StartTime, clip.EndTime))
            {
                if (clip.Parent != null && clip.Parent is ActionTrack track)
                {
                    track.DeleteClip(clip);
                }

                Clips.Add(clip);
                Root.Validate();
            }

            return clip;
        }

        /// <summary>从轨道移除指定片段。</summary>
        public void DeleteClip(ActionClip clip)
        {
            Clips.Remove(clip);
            Root.Validate();
        }
    }
}