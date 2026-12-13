using System.IO;
using System.Linq;
using ActionSequenceEditor.Serialization;
using UnityEngine;

namespace MechStorm.Presentation.Actions
{
    /// <summary>从正式机兵序列提取单段攻击的命中时间，不依赖编辑器类型发现。</summary>
    public static class MechAttackTiming
    {
        /// <summary>仅接受从零开始、与原动画等长的单片段和一个启用的命中点。</summary>
        public static float ReadHitTime(byte[] bytes, string key, float clipLength)
        {
            var context = new SequenceFormatContext(new[]
            {
                typeof(MechActionSequence), typeof(MechAnimationTrack), typeof(MechAnimationClip),
                typeof(MechEventTrack), typeof(HitMarker)
            });
            var sequence = (MechActionSequence)new SequenceJsonFormat().Deserialize(bytes, context);
            var tracks = sequence.AllTracks.Where(track => track.IsActive);
            var clips = tracks.OfType<MechAnimationTrack>().SelectMany(track => track.Clips).ToArray();
            if (clips.Length != 1 || clips[0] is not MechAnimationClip clip || clip.AnimationKey != key ||
                clip.StartTime != 0 || !Mathf.Approximately(clip.Length, clipLength))
                throw new InvalidDataException($"{key} 需要一个从零开始、与源动画等长的同名片段。");

            var hits = tracks.OfType<MechEventTrack>().SelectMany(track => track.Clips).OfType<HitMarker>().ToArray();
            if (hits.Length != 1 || !(hits[0].StartTime > 0 && hits[0].StartTime <= clipLength && hits[0].StartTime <= sequence.Length))
                throw new InvalidDataException($"{key} 需要且仅允许一个位于动画和序列内的正时间 Hit。");
            return hits[0].StartTime;
        }
    }
}
