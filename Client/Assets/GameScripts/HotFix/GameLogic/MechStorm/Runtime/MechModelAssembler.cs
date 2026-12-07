using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameConfig.Mech;
using UnityEngine;

namespace MechStorm.Presentation.Units
{
    /// <summary>按配装生成机体与手持武器，实例随调用方提供的父节点销毁。</summary>
    internal static class MechModelAssembler
    {
        /// <summary>将武器装到指定手槽并应用共享握姿，返回装配好的机体。</summary>
        internal static async UniTask<GameObject> AssembleAsync(string modelAddress, Transform parent,
            IEnumerable<MechLoadoutWeapon> mounts, MechGripPoses grips, string stanceKey, CancellationToken token)
        {
            var model = await GameModule.Resource.LoadGameObjectAsync(modelAddress, parent, token);
            token.ThrowIfCancellationRequested();
            if (!model) throw new InvalidOperationException($"无法加载机兵模型 {modelAddress}。");
            var animator = model.GetComponent<Animator>();
            foreach (var mount in mounts)
            {
                bool right = mount.WeaponMount == WeaponMount.RightHand;
                var hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                var socket = hand.Find(right ? "WeaponSocket_R" : "WeaponSocket_L");
                if (!socket) throw new InvalidOperationException($"{modelAddress} 缺少 {mount.WeaponMount} 武器挂点。");
                string address = mount.WeaponId_Ref.PrefabAddress;
                var weapon = await GameModule.Resource.LoadGameObjectAsync(address, socket, token);
                token.ThrowIfCancellationRequested();
                if (!weapon) throw new InvalidOperationException($"无法加载武器 {address}。");
                grips.Apply(weapon.transform, stanceKey, right);
            }
            return model;
        }
    }
}
