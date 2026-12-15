using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MechStorm.Editor
{
    /// <summary>创建机兵变体或补齐空挂点，播放组件由运行时装配。</summary>
    internal static class MechUnitPrefabAuthoring
    {
        /// <summary>项目机兵目录。</summary>
        private const string Folder = "Assets/AssetRaw/Actor/Mechs";
        /// <summary>其余机兵复用 01 的右手标定。</summary>
        internal const string Target = Folder + "/MechUnit_01.prefab";

        /// <summary>写入前检查整批来源和挂点，保留已有标定。</summary>
        [MenuItem("MechStorm/Prefab/Prepare MechUnit 01-04 With Both Hands")]
        private static void PrepareFour()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("请在编辑模式下关闭预制体编辑后操作。");
            var models = new (string path, GameObject source, bool existing)[4];
            // 仅在 01 尚无挂点时使用初始标定，不包含具体握姿。
            var position = new Vector3(0.149761f, -0.82117f, -0.025453f);
            var rotation = new Quaternion(-0.053949114f, 0.7714094f, -0.6302299f, -0.069479324f);
            for (int i = 0; i < models.Length; i++)
            {
                string path = $"{Folder}/MechUnit_{i + 1:00}.prefab";
                var source = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/PolygonMech/Prefabs/Vehicles/SM_Veh_Mech_{i + 1:00}.prefab");
                var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!source || ((File.Exists(path) || File.Exists(path + ".meta")) &&
                    (!existing || PrefabUtility.GetPrefabAssetType(existing) != PrefabAssetType.Variant || PrefabUtility.GetCorrespondingObjectFromSource(existing) != source)))
                    throw new InvalidOperationException("缺少源模型或目标不是对应的变体：" + path);
                var animator = (existing ? existing : source).GetComponent<Animator>();
                if (!animator || !animator.isHuman || !animator.avatar.isValid)
                    throw new InvalidOperationException("需要有效的人形骨骼：" + path);
                var right = animator.GetBoneTransform(HumanBodyBones.RightHand).Find("WeaponSocket_R");
                var left = animator.GetBoneTransform(HumanBodyBones.LeftHand).Find("WeaponSocket_L");
                if ((right && right.childCount != 0) || (left && left.childCount != 0))
                    throw new InvalidOperationException("正式机兵挂点应为空：" + path);
                if (i == 0 && right)
                {
                    position = right.localPosition;
                    rotation = right.localRotation;
                }
                if (!existing || !left || !right) models[i] = (path, source, existing != null);
            }

            if (!AssetDatabase.IsValidFolder(Folder) && string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets/AssetRaw/Actor", "Mechs")))
                throw new IOException("无法创建 " + Folder);
            foreach (var (path, source, existing) in models)
            {
                if (!source) continue;
                var scene = existing ? default : EditorSceneManager.NewPreviewScene();
                try
                {
                    var mech = existing ? PrefabUtility.LoadPrefabContents(path) : (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
                    try
                    {
                        Configure(mech, Path.GetFileNameWithoutExtension(path), existing, position, rotation);
                        if (!PrefabUtility.SaveAsPrefabAsset(mech, path)) throw new IOException("无法保存 " + path);
                    }
                    finally { if (existing) PrefabUtility.UnloadPrefabContents(mech); }
                }
                finally { if (!existing) EditorSceneManager.ClosePreviewScene(scene); }
            }
        }

        /// <summary>只初始化新变体的 Animator，缺失左挂点时按机体中面对称生成。</summary>
        private static void Configure(GameObject mech, string name, bool existing, Vector3 position, Quaternion rotation)
        {
            var animator = mech.GetComponent<Animator>();
            if (!existing)
            {
                mech.name = name;
                animator.applyRootMotion = false;
                animator.runtimeAnimatorController = null;
                PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            }
            var right = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var r = right.Find("WeaponSocket_R");
            if (!r) r = AddSlot(right, "WeaponSocket_R", position, rotation);
            if (left.Find("WeaponSocket_L")) return;
            var root = mech.transform;
            Vector3 Mirror(Vector3 v) => new Vector3(-v.x, v.y, v.z);
            var point = root.TransformPoint(Mirror(root.InverseTransformPoint(r.position)));
            var forward = root.TransformDirection(Mirror(root.InverseTransformDirection(r.forward)));
            var up = root.TransformDirection(Mirror(root.InverseTransformDirection(r.up)));
            AddSlot(left, "WeaponSocket_L", left.InverseTransformPoint(point), Quaternion.Inverse(left.rotation) * Quaternion.LookRotation(forward, up));
        }

        /// <summary>新挂点归属变体所在的临时场景。</summary>
        private static Transform AddSlot(Transform hand, string name, Vector3 position, Quaternion rotation)
        {
            var slot = new GameObject(name);
            SceneManager.MoveGameObjectToScene(slot, hand.gameObject.scene);
            slot.transform.SetParent(hand, false);
            slot.transform.SetLocalPositionAndRotation(position, rotation);
            return slot.transform;
        }
    }
}
