using System;
using System.Collections.Generic;
using System.Linq;
using ActionSequenceEditor.Model;
using UnityEngine;

namespace ActionSequenceEditor.Presentation
{
    /// <summary>从当前序列和启用轨道的片段构建显示快照，不推进播放头或触发事件。</summary>
    public sealed class SequenceViewSnapshotBuilder
    {
        /// <summary>获取当前编辑序列的回调。</summary>
        private readonly Func<ActionSequence> getSequence;
        /// <summary>计算或读取时间的位置。</summary>
        private readonly Func<float> time;
        /// <summary>用获取当前编辑序列的回调和计算或读取时间的位置初始化 SequenceViewSnapshotBuilder。</summary>
        public SequenceViewSnapshotBuilder(Func<ActionSequence> getSequence, Func<float> time)
        { this.getSequence = getSequence ?? throw new ArgumentNullException(nameof(getSequence)); this.time = time ?? throw new ArgumentNullException(nameof(time)); }
        /// <summary>用同一个播放头时间计算所有片段的权重；不按时间剔除片段。</summary>
        public SequenceViewSnapshot Capture()
        {
            var sequence = getSequence(); var currentTime = time();
            SequenceNodeSnapshot Node(object value, ActionClip clip = null)
            {
                var fields = new Dictionary<string, object>();
                foreach (var description in FieldDescriptor.For(value.GetType()))
                {
                    var field = description.Field; var item = field.GetValue(value);
                    if (item == null || item is string || item.GetType().IsPrimitive || item.GetType().IsEnum
                        || item is decimal || item is Vector2 || item is Vector3 || item is Vector4 || item is Color)
                        fields[field.Name] = item;
                    // 曲线可修改，复制关键帧和循环模式，避免视图改到序列中的曲线。
                    else if (item is AnimationCurve curve)
                        fields[field.Name] = new AnimationCurve(curve.keys) { preWrapMode = curve.preWrapMode, postWrapMode = curve.postWrapMode };
                }
                var loop = clip as ISubClipContainable;
                return new SequenceNodeSnapshot(value.GetType(), clip?.StartTime ?? 0, clip?.Length ?? 0,
                    clip?.GetClipWeight(currentTime - clip.StartTime) ?? 1, loop?.SubClipOffset ?? 0,
                    loop?.SubClipSpeed ?? 1, loop?.SubClipLength ?? 0, fields);
            }
            return new SequenceViewSnapshot(sequence?.GetType(), currentTime, sequence?.Length ?? 0, sequence == null ? null : Node(sequence),
                sequence == null ? Array.Empty<SequenceNodeSnapshot>() : sequence.AllTracks.Where(track => track.IsActive)
                    .SelectMany(track => track.Clips).Select(clip => Node(clip, clip)).ToArray());
        }
    }
}
