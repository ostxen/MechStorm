using System;
using UnityEngine;

namespace MechStorm.Presentation.Units
{
    /// <summary>按持械待机键保存同一握姿共享的武器装配偏移。</summary>
    [Serializable]
    public sealed class MechGripPoses
    {
        /// <summary>武器相对手部槽位的本地变换。</summary>
        [Serializable]
        private struct Offset
        {
            public Vector3 position;
            public Vector3 euler;
        }

        /// <summary>一种握姿的双手装配参数。</summary>
        [Serializable]
        private struct Entry
        {
            public string stance;
            public Offset left;
            public Offset right;
        }

        /// <summary>资源中声明的握姿。</summary>
        [SerializeField] private Entry[] poses;

        /// <summary>覆盖武器的本地位置与旋转；未配置的握姿回到槽位原点。</summary>
        public void Apply(Transform weapon, string stance, bool rightHand)
        {
            Offset offset = default;
            foreach (var entry in poses)
            {
                if (entry.stance != stance) continue;
                offset = rightHand ? entry.right : entry.left;
                break;
            }
            weapon.SetLocalPositionAndRotation(offset.position, Quaternion.Euler(offset.euler));
        }
    }
}
