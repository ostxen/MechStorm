using System.Reflection;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ActionSequenceEditor.Model
{
    /// <summary>保存片段作者参数，时间候选的编辑规则由领域校验统一处理。</summary>
    [Serializable]
    public abstract class ActionClip : IClip
    {
        /// <summary>片段在序列中的开始时间（秒）。</summary>
        [SerializeField] private float startTime;
        /// <summary>序列或片段的时长（秒）。</summary>
        [SerializeField] [HideInInspector] protected float length = 1f;
        /// <summary>显示给用户的名称。</summary>
        [SerializeField] private string name;
        

        /// <summary>时间轴上的时长（秒）。</summary>
        [MenuName("片段长度")]
        public virtual float Length
        {
            get => length;
            set
            {
                length = value;
            }
        }

        /// <summary>对节点内容的简短说明。</summary>
        public virtual string Info
        {
            get
            {
                var nameAtt = GetType().GetCustomAttribute<NameAttribute>(true);
                if (nameAtt != null) return nameAtt.name;

                return TypeDisplayName.From(GetType());
            }
        }

        /// <summary>节点配置是否有效。</summary>
        public virtual bool IsValid => false;

        /// <summary>所属序列的根节点。</summary>
        public IDirector Root => Parent?.Root;

        /// <summary>层级中的直接父节点。</summary>
        public IDirectable Parent { get; private set; }

        /// <summary>当前节点的直接子项。</summary>
        IEnumerable<IDirectable> IDirectable.Children => null;

        /// <summary>此节点关联的场景对象。</summary>
        public GameObject Actor => Parent?.Actor;

        /// <summary>展示或查找时使用的名称。</summary>
        public string Name
        {
            get => name;
            set => name = value;
        }
        

        /// <summary>节点在序列中的开始时间（秒）。</summary>
        [MenuName("开始时间")]
        public float StartTime
        {
            get => startTime;
            set
            {
                if (float.IsNaN(value) || float.IsInfinity(value)) throw new System.IO.InvalidDataException("开始时间必须为有限数值。");
                // 仅处理负起点，不用显示精度阈值丢弃有效位或负零。
                startTime = value < 0 ? 0 : value;
            }
        }

        /// <summary>节点在序列中的结束时间（秒）。</summary>
        [MenuName("结束时间")]
        public float EndTime
        {
            get => StartTime + Length;
            set
            {
                if (float.IsNaN(value) || float.IsInfinity(value)) throw new System.IO.InvalidDataException("结束时间必须为有限数值。");
                Length = Mathf.Max(value - StartTime, 0);
                BlendOut = Mathf.Clamp(BlendOut, 0, Length - BlendIn);
                BlendIn = Mathf.Clamp(BlendIn, 0, Length - BlendOut);
            }
        }

        /// <summary>当前对象是否启用或事务是否仍有效。</summary>
        public bool IsActive
        {
            get => Parent?.IsActive ?? false;
            set { }
        }

        /// <summary>节点是否禁止编辑。</summary>
        public bool IsLocked
        {
            get { return Parent != null && Parent.IsLocked; }
            set { }
        }

        /// <summary>片段淡入时长（秒）。</summary>
        public virtual float BlendIn
        {
            get => 0;
            set { }
        }

        /// <summary>片段淡出时长（秒）。</summary>
        public virtual float BlendOut
        {
            get => 0;
            set { }
        }

        /// <summary>是否允许与相邻片段交叉混合。</summary>
        public virtual bool CanCrossBlend { get; }

        /// <summary>将手工设定的混合时长约束在片段内。</summary>
        internal virtual void ConstrainAuthoredBlends()
        {
            var maximumOut = Mathf.Max(0, Length - Mathf.Max(0, BlendIn));
            if (this.CanBlendOut() && BlendOut > maximumOut) BlendOut = maximumOut;
            var maximumIn = Mathf.Max(0, Length - Mathf.Max(0, BlendOut));
            if (this.CanBlendIn() && BlendIn > maximumIn) BlendIn = maximumIn;
        }

        /// <summary>在序列化前同步需要保存的数据。</summary>
        public virtual void OnBeforeSerialize()
        {
        }

        /// <summary>在反序列化后恢复运行所需的数据。</summary>
        public virtual void OnAfterDeserialize()
        {
        }

        /// <summary>建立对象间的关联和初始状态。</summary>
        public bool Initialize()
        {
            return true;
        }

        /// <summary>校验当前对象并恢复必要的关联。</summary>
        public void Validate(IDirector root, IDirectable parent)
        {
            Parent = parent;
        }


        /// <summary>动画参数实际作用的目标对象。</summary>
        public object AnimatedParametersTarget { get; }

        /// <summary>取得时间轴中的下一个片段。</summary>
        public ActionClip GetNextClip()
        {
            return this.GetNextSibling<ActionClip>();
        }

        /// <summary>计算片段在给定时间的混合权重。</summary>
        public float GetClipWeight(float localTime)
        {
            return GetClipWeight(localTime, BlendIn, BlendOut);
        }

        /// <summary>计算片段在给定时间的混合权重。</summary>
        public float GetClipWeight(float localTime, float blendDuration)
        {
            return GetClipWeight(localTime, blendDuration, blendDuration);
        }

        /// <summary>计算片段在给定时间的混合权重。</summary>
        public float GetClipWeight(float localTime, float blendIn, float blendOut)
        {
            return this.GetWeight(localTime, blendIn, blendOut);
        }
        
        #region 混合切片

        /// <summary>设置与前一个片段重叠造成的淡入。</summary>
        public virtual void SetCrossBlendIn(float value)
        {
        }

        /// <summary>设置与后一个片段重叠造成的淡出。</summary>
        public virtual void SetCrossBlendOut(float value)
        {
        }

        #endregion

        /// <summary>完成新节点创建后的初始化。</summary>
        public void PostCreate(IDirectable parent)
        {
            Parent = parent;
        }
    }


    /// <summary>点事件的有效时长固定为零，基类存储字段仍原样保留。</summary>
    [Serializable]
    public abstract class PointClip : ActionClip
    {
        /// <summary>时间轴上的时长（秒）。</summary>
        public override float Length
        {
            get => 0;
        }
    }

    /// <summary>区分作者渐变参数与邻接片段计算出的交叉混合参数。</summary>
    [Serializable]
    public abstract class CrossBlendClip : ActionClip
    {
        /// <summary>手工设置的淡入时长（秒）。</summary>
        [SerializeField] [HideInInspector] protected float blendIn = 0f;
        /// <summary>手工设置的淡出时长（秒）。</summary>
        [SerializeField] [HideInInspector] protected float blendOut = 0f;

        /// <summary>由片段重叠产生的淡入时长。</summary>
        [SerializeField] [HideInInspector] private float CrossBlendIn = 0f;
        /// <summary>由片段重叠产生的淡出时长。</summary>
        [SerializeField] [HideInInspector] private float CrossBlendOut = 0f;


        /// <summary>是否允许与相邻片段交叉混合。</summary>
        public override bool CanCrossBlend => true;

        /// <summary>只收敛作者渐变，不能把邻接计算缓存写回作者字段。</summary>
        internal override void ConstrainAuthoredBlends()
        {
            var maximumOut = Mathf.Max(0, Length - Mathf.Max(0, blendIn));
            if (this.CanBlendOut() && blendOut > maximumOut) blendOut = maximumOut;
            var maximumIn = Mathf.Max(0, Length - Mathf.Max(0, blendOut));
            if (this.CanBlendIn() && blendIn > maximumIn) blendIn = maximumIn;
        }
        /// <summary>片段淡入时长（秒）。</summary>
        [MenuName("渐入时间")]
        public override float BlendIn
        {
            get
            {
                if (CrossBlendIn > 0)
                {
                    return CrossBlendIn;
                }

                return blendIn;
            }
            set
            {
                blendIn = value;
                if (blendIn < 0)
                {
                    blendIn = 0;
                }
                else if (blendIn > Length - BlendOut)
                {
                    blendIn = Length - BlendOut;
                }
            }
        }

        /// <summary>片段淡出时长（秒）。</summary>
        [MenuName("渐出时间")]
        public override float BlendOut
        {
            get
            {
                if (CrossBlendOut > 0)
                {
                    return CrossBlendOut;
                }

                return blendOut;
            }
            set
            {
                blendOut = value;
                if (blendOut < 0)
                {
                    blendOut = 0;
                }
                else if (blendOut > Length - BlendIn)
                {
                    blendOut = Length - BlendIn;
                }
            }
        }

        /// <summary>设置与前一个片段重叠造成的淡入。</summary>
        public override void SetCrossBlendIn(float value)
        {
            CrossBlendIn = value;
        }

        /// <summary>设置与后一个片段重叠造成的淡出。</summary>
        public override void SetCrossBlendOut(float value)
        {
            CrossBlendOut = value;
        }
    }
}