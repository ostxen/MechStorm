using System;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Model;
using ActionSequenceEditor.Presentation;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>可选的源动画时间基准，不改变项目吸附设置。</summary>
    public interface ISequenceFrameSource
    {
        /// <summary>播放头不在有效片段内时返回空。</summary>
        FrameGrid? GetFrames(ActionSequence sequence, float time);
    }

    /// <summary>仅新建文档时按项目资源补全预置，不参与反序列化和撤销。</summary>
    public interface ISequencePreset
    {
        /// <summary>该预置所适用的文档类型。</summary>
        Type SequenceType { get; }
        /// <summary>在初次保存前填充默认值。</summary>
        void Initialize(ActionSequence sequence);
    }

    /// <summary>类型目录检查先于业务构造，避免菜单或保存发现执行未知构造器。</summary>
    public sealed class SequenceFactory : ISequenceFactory
    {
        /// <summary>判断给定类型能否实例化。</summary>
        public static bool CanCreate(Type type) => type != null && typeof(ActionSequence).IsAssignableFrom(type)
            && !type.IsAbstract && !type.ContainsGenericParameters && type.GetConstructor(Type.EmptyTypes) != null
            && SequenceFormats.Context.ContainsType(type);

        /// <summary>创建调用方所需的实例。</summary>
        public ActionSequence Create(Type type)
        {
            if (!CanCreate(type)) throw new ArgumentException("不能创建此序列类型。", nameof(type));
            var sequence = (ActionSequence)Activator.CreateInstance(type);
            FindPreset(type)?.Initialize(sequence);
            return sequence;
        }

        /// <summary>播放和新建使用同一业务类型注册。</summary>
        internal static ISequencePreset FindPreset(Type type)
        {
            foreach (var candidate in UnityEditor.TypeCache.GetTypesDerivedFrom<ISequencePreset>())
            {
                if (candidate.IsAbstract || candidate.ContainsGenericParameters || !ProductTypeFilter.Includes(candidate)) continue;
                var preset = (ISequencePreset)Activator.CreateInstance(candidate);
                if (preset.SequenceType == type) return preset;
            }
            return null;
        }
    }
}
