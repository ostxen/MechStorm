using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ActionSequenceEditor.Presentation
{
    /// <summary>扩展显示帧只包含值副本，节点不提供作者身份或修改入口。</summary>
    public sealed class SequenceNodeSnapshot
    {
        /// <summary>值对应的实际类型。</summary>
        public Type Type { get; }
        /// <summary>起始时间（秒）。</summary>
        public float Start { get; }
        /// <summary>时间轴上的时长（秒）。</summary>
        public float Length { get; }
        /// <summary>结束时间（秒）。</summary>
        public float End => Start + Length;
        /// <summary>当前时间对应的片段混合权重。</summary>
        public float Weight { get; }
        /// <summary>子片段循环的起始偏移。</summary>
        public float LoopOffset { get; }
        /// <summary>子片段的播放倍率。</summary>
        public float LoopSpeed { get; }
        /// <summary>一轮子片段的时长。</summary>
        public float LoopLength { get; }
        /// <summary>供读取或编辑的字段集合。</summary>
        private readonly IReadOnlyDictionary<string, object> fields;
        /// <summary>用菜单项或资源对应的类型和起始时间（秒）初始化 SequenceNodeSnapshot。</summary>
        public SequenceNodeSnapshot(Type type, float start, float length, float weight, float loopOffset, float loopSpeed,
            float loopLength, IDictionary<string, object> fields)
        {
            Type = type; Start = start; Length = length; Weight = weight;
            LoopOffset = loopOffset; LoopSpeed = loopSpeed; LoopLength = loopLength;
            this.fields = new ReadOnlyDictionary<string, object>(new Dictionary<string, object>(fields));
        }
        /// <summary>按字段名读取指定类型的显示值；缺失或类型不匹配时返回后备值。</summary>
        public T Field<T>(string name, T fallback = default) => fields.TryGetValue(name, out var value) && value is T result ? result : fallback;
    }
    /// <summary>保存一次读取到的序列和片段显示数据。</summary>
    public sealed class SequenceViewSnapshot
    {
        /// <summary>值对应的实际类型。</summary>
        public Type Type { get; }
        /// <summary>时间轴位置（秒）。</summary>
        public float Time { get; }
        /// <summary>时间轴上的时长（秒）。</summary>
        public float Length { get; }
        /// <summary>当前操作关联的序列。</summary>
        public SequenceNodeSnapshot Sequence { get; }
        /// <summary>当前轨道或快照中的片段。</summary>
        public IReadOnlyList<SequenceNodeSnapshot> Clips { get; }
        /// <summary>用菜单项或资源对应的类型和计算或读取时间的位置初始化 SequenceViewSnapshot。</summary>
        public SequenceViewSnapshot(Type type, float time, float length, SequenceNodeSnapshot sequence, SequenceNodeSnapshot[] clips)
        { Type = type; Time = time; Length = length; Sequence = sequence; Clips = Array.AsReadOnly((SequenceNodeSnapshot[])clips.Clone()); }
    }

}
