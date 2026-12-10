using System.Collections.Generic;
using UnityEngine;

namespace ActionSequenceEditor
{
    /// <summary>定义时间对象的遍历、状态及生命周期，不携带编辑器视图。</summary>
    public interface IDirectable : IData
    {
        /// <summary>所属序列的根节点。</summary>
        IDirector Root { get; }
        /// <summary>层级中的直接父节点。</summary>
        IDirectable Parent { get; }
        /// <summary>当前节点的直接子项。</summary>
        IEnumerable<IDirectable> Children { get; }

        /// <summary>此节点关联的场景对象。</summary>
        GameObject Actor { get; }
        /// <summary>展示或查找时使用的名称。</summary>
        string Name { get; }

        /// <summary>当前对象是否启用或事务是否仍有效。</summary>
        bool IsActive { get; set; }
        /// <summary>节点是否禁止编辑。</summary>
        bool IsLocked { get; set; }

        /// <summary>节点在序列中的开始时间（秒）。</summary>
        float StartTime { get; }
        /// <summary>节点在序列中的结束时间（秒）。</summary>
        float EndTime { get; }

        /// <summary>片段淡入时长（秒）。</summary>
        float BlendIn { get; set; }
        /// <summary>片段淡出时长（秒）。</summary>
        float BlendOut { get; set; }
        /// <summary>是否允许与相邻片段交叉混合。</summary>
        bool CanCrossBlend { get; }

        /// <summary>校验当前对象并恢复必要的关联。</summary>
        void Validate(IDirector root, IDirectable parent);
        /// <summary>建立对象间的关联和初始状态。</summary>
        bool Initialize();
        /// <summary>在序列化前同步需要保存的数据。</summary>
        void OnBeforeSerialize();
        /// <summary>在反序列化后恢复运行所需的数据。</summary>
        void OnAfterDeserialize();
    }


    /// <summary>提供片段参数求值目标，不决定预览资源的创建和释放。</summary>
    public interface IClip : IDirectable
    {
        /// <summary>动画参数实际作用的目标对象。</summary>
        object AnimatedParametersTarget { get; }
    }
}