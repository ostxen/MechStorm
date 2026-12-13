using System.Collections.Generic;
using UnityEngine;

namespace TEngine.Extensions.PlayableAnimation
{
    /// <summary>
    /// 保存动画标识与 Clip 引用，供 Controller 同步绑定动画集合。
    /// </summary>
    [CreateAssetMenu(
        fileName = "AnimationClipLibrary",
        menuName = "TEngine/Animation/Animation Clip Library")]
    public sealed class AnimationClipLibrary : ScriptableObject
    {
        [SerializeField]
        private List<AnimationClipConfig> _entries =
            new List<AnimationClipConfig>();

        public IReadOnlyList<AnimationClipConfig> Entries => _entries;

        public bool TryGet(
            AnimationId animationId,
            out AnimationClipConfig entry)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                var candidate = _entries[i];
                if (candidate != null &&
                    candidate.Id == animationId)
                {
                    entry = candidate;
                    return true;
                }
            }

            entry = null;
            return false;
        }
    }
}
