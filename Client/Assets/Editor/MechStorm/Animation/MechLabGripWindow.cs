using System;
using System.Linq;
using MechStorm.Presentation.Units;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MechStorm.Editor
{
    /// <summary>在动画实验场景内分别调整两只手的握姿和预览武器。</summary>
    internal sealed class MechLabGripWindow : EditorWindow
    {
        /// <summary>正式双手握姿配置。</summary>
        private const string Profiles = "Assets/AssetRaw/Actor/Animations/MechGripPoses.json";
        /// <summary>两手待替换的预览资源。</summary>
        private GameObject _leftWeapon, _rightWeapon;

        /// <summary>读取正式装配使用的握姿，调试不回写配置。</summary>
        internal static MechGripPoses LoadPoses()
        {
            var config = AssetDatabase.LoadAssetAtPath<TextAsset>(Profiles);
            if (!config) throw new InvalidOperationException("缺少握姿配置：" + Profiles);
            return JsonUtility.FromJson<MechGripPoses>(config.text);
        }

        /// <summary>新场景使用正式双手挂点，不把临时搭建过程加入用户撤销栈。</summary>
        internal static void SetupPreview(Animator animator, GameObject sword, MechGripPoses poses)
        {
            Attach(HumanBodyBones.LeftHand, "L", false);
            Attach(HumanBodyBones.RightHand, "R", true);

            void Attach(HumanBodyBones hand, string suffix, bool right)
            {
                var socket = animator.GetBoneTransform(hand).Find("WeaponSocket_" + suffix);
                if (!socket || socket.childCount != 0) throw new InvalidOperationException("需要空挂点 WeaponSocket_" + suffix);
                var offset = new GameObject("GripOffset_" + suffix).transform;
                SceneManager.MoveGameObjectToScene(offset.gameObject, socket.gameObject.scene);
                offset.SetParent(socket, false);
                poses.Apply(offset, "DualSword.Idle", right);
                InstantiatePreview(offset, sword);
            }
        }

        /// <summary>偏移由父节点承担，模型实例不重复叠加。</summary>
        private static GameObject InstantiatePreview(Transform offset, GameObject prefab)
        {
            var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, offset);
            item.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            PrefabUtility.RecordPrefabInstancePropertyModifications(item.transform);
            return item;
        }

        /// <summary>打开实验场景握姿调试窗口。</summary>
        [MenuItem("MechStorm/Animation/调试武器握姿")]
        private static void Open() => GetWindow<MechLabGripWindow>("调试武器握姿");

        /// <summary>只允许修改实验场景实例。</summary>
        private void OnGUI()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != MechAnimationLabAuthoring.ScenePath || PrefabStageUtility.GetCurrentPrefabStage() != null || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.HelpBox("请在编辑模式下打开 MechAnimationLab。", MessageType.Info);
                return;
            }
            var actor = scene.GetRootGameObjects().FirstOrDefault(x => x.name == MechAnimationLabAuthoring.ActorName);
            var anim = actor ? actor.GetComponentInChildren<Animator>() : null;
            var left = anim ? anim.GetBoneTransform(HumanBodyBones.LeftHand)?.Find("WeaponSocket_L") : null;
            var right = anim ? anim.GetBoneTransform(HumanBodyBones.RightHand)?.Find("WeaponSocket_R") : null;
            if (!left || !right) { EditorGUILayout.HelpBox("未找到机兵 01 的左右手挂点。", MessageType.Warning); return; }
            if (GUILayout.Button("建立左右手偏移节点（保留当前握姿）"))
            {
                if (!CanInstall(left) || !CanInstall(right))
                    ShowNotification(new GUIContent("每个槽位最多保留一件武器，再建立偏移节点。"));
                else { EnsureOffset(left, "GripOffset_L"); EnsureOffset(right, "GripOffset_R"); }
            }
            DrawHand(left.Find("GripOffset_L"), false, ref _leftWeapon);
            DrawHand(right.Find("GripOffset_R"), true, ref _rightWeapon);
        }

        /// <summary>不猜测多个直接子物体的用途。</summary>
        private static bool CanInstall(Transform socket) => socket.childCount <= 1;

        /// <summary>把原武器的位置和旋转移至偏移节点，保持原武器外观。</summary>
        internal static Transform EnsureOffset(Transform socket, string name)
        {
            var existing = socket.Find(name);
            if (existing) return existing;
            if (!CanInstall(socket)) throw new InvalidOperationException("槽位下有多个子物体。");
            var weapon = socket.childCount == 1 ? socket.GetChild(0) : null;
            var offset = new GameObject(name).transform;
            SceneManager.MoveGameObjectToScene(offset.gameObject, socket.gameObject.scene);
            Undo.RegisterCreatedObjectUndo(offset.gameObject, "建立握姿偏移");
            Undo.SetTransformParent(offset, socket, "建立握姿偏移");
            offset.localScale = Vector3.one;
            offset.SetLocalPositionAndRotation(weapon ? weapon.localPosition : Vector3.zero, weapon ? weapon.localRotation : Quaternion.identity);
            if (weapon)
            {
                var scale = weapon.localScale;
                Undo.SetTransformParent(weapon, offset, "保留当前武器");
                Undo.RecordObject(weapon, "保留当前握姿");
                weapon.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                weapon.localScale = scale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(weapon);
            }
            return offset;
        }

        /// <summary>单手偏移与预览实例操作。</summary>
        private static void DrawHand(Transform offset, bool right, ref GameObject prefab)
        {
            if (!offset) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(right ? "右手" : "左手", EditorStyles.boldLabel);
            if (GUILayout.Button("选择偏移节点")) Selection.activeTransform = offset;
            prefab = (GameObject)EditorGUILayout.ObjectField("替换用武器", prefab, typeof(GameObject), false);
            using (new EditorGUI.DisabledScope(!prefab || !PrefabUtility.IsPartOfPrefabAsset(prefab) || offset.childCount > 1))
                if (GUILayout.Button("换武器（保留偏移）")) ReplaceWeapon(offset, prefab);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("使用双剑握姿"))
                {
                    var poses = LoadPoses();
                    Undo.RecordObject(offset, "使用双剑握姿");
                    poses.Apply(offset, "DualSword.Idle", right);
                }
                if (GUILayout.Button("偏移归零"))
                {
                    Undo.RecordObject(offset, "偏移归零");
                    offset.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                }
            }
        }

        /// <summary>只替换偏移节点下的预览实例，新武器不重复叠加握姿。</summary>
        internal static void ReplaceWeapon(Transform offset, GameObject prefab)
        {
            var previous = offset.childCount == 1 ? offset.GetChild(0) : null;
            var item = InstantiatePreview(offset, prefab);
            Undo.RegisterCreatedObjectUndo(item, "替换预览武器");
            if (previous) Undo.DestroyObjectImmediate(previous.gameObject);
        }
    }
}
