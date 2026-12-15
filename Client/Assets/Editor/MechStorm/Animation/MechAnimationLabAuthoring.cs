using System;
using System.IO;
using MechStorm.AnimationLab;
using TEngine.Extensions.PlayableAnimation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MechStorm.Editor
{
    /// <summary>从正式机兵和已有实验动画库建立独立预览场景。</summary>
    internal static class MechAnimationLabAuthoring
    {
        /// <summary>实验场景与动画库所在目录。</summary>
        private const string Folder = "Assets/Scenes/MechAnimationLab";
        /// <summary>握姿调试窗口限定的场景。</summary>
        internal const string ScenePath = Folder + "/MechAnimationLab.unity";
        /// <summary>沿用已有场景的角色根节点名称。</summary>
        internal const string ActorName = "SM_Veh_Mech_01";
        /// <summary>实验场景将五米地板缩放为一米。</summary>
        private const float Scale = 0.2f;
        /// <summary>中心格外的地板圈数。</summary>
        private const int BoardRadius = 2;

        /// <summary>仅创建缺失的场景，不改写已有场景和动画库。</summary>
        [MenuItem("MechStorm/Animation/Create Mech Animation Lab")]
        private static void CreateLab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("请在编辑模式下关闭预制体编辑后操作。");
            if (File.Exists(ScenePath) || File.Exists(ScenePath + ".meta"))
                throw new InvalidOperationException("实验场景已存在，请直接打开：" + ScenePath);
            var library = Require<AnimationClipLibrary>(Folder + "/MechAnimationLabClips.asset");
            var mech = Require<GameObject>(MechUnitPrefabAuthoring.Target);
            var tile = Require<GameObject>(HangarBoardAuthoring.Tile);
            var sword = Require<GameObject>(WeaponPrefabAuthoring.Target("Sword"));
            var poses = MechLabGripWindow.LoadPoses();
            var original = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                if (!SceneManager.SetActiveScene(scene)) throw new InvalidOperationException("无法激活实验场景。");
                BuildFloor(tile);
                var actor = (GameObject)PrefabUtility.InstantiatePrefab(mech, scene);
                actor.name = ActorName;
                actor.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                actor.transform.localScale = Vector3.one * Scale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(actor);
                PrefabUtility.RecordPrefabInstancePropertyModifications(actor.transform);
                var animator = actor.GetComponent<Animator>();
                ConfigureActor(animator, library);
                MechLabGripWindow.SetupPreview(animator, sword, poses);
                BuildView();
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("无法保存 " + ScenePath);
            }
            finally
            {
                SceneManager.SetActiveScene(original);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>创建前定位缺少的项目依赖。</summary>
        private static T Require<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path)
            ?? throw new InvalidOperationException("缺少实验场景依赖：" + path);

        /// <summary>播放组件仅添加到实验场景实例。</summary>
        private static void ConfigureActor(Animator animator, AnimationClipLibrary library)
        {
            var player = animator.gameObject.AddComponent<PlayableAnimationController>();
            var serialized = new SerializedObject(player);
            serialized.FindProperty("_library").objectReferenceValue = library;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            animator.gameObject.AddComponent<MechAnimationLabPlayer>();
        }

        /// <summary>只用正式地图已有的单格资源铺设实验地面。</summary>
        private static void BuildFloor(GameObject source)
        {
            var floor = new GameObject("PolygonMech Floor (5 x 5)").transform;
            var bounds = source.GetComponent<MeshFilter>().sharedMesh.bounds;
            var pivot = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z) * Scale;
            for (var z = -BoardRadius; z <= BoardRadius; z++)
            for (var x = -BoardRadius; x <= BoardRadius; x++)
            {
                var tile = (GameObject)PrefabUtility.InstantiatePrefab(source, floor);
                tile.name = $"Floor {x:+0;-0;0},{z:+0;-0;0}";
                tile.transform.localScale = Vector3.one * Scale;
                tile.transform.localPosition = new Vector3(x, 0, z) - pivot;
                PrefabUtility.RecordPrefabInstancePropertyModifications(tile.transform);
            }
        }

        /// <summary>布置预览灯光和远近两个视角。</summary>
        private static void BuildView()
        {
            var light = new GameObject("Key Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(52f, -30f, 0f);
            RenderSettings.sun = light;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.48f, 0.52f, 0.58f);
            var camera = MakeCamera("Tactical Camera", new Vector3(4f, 5.5f, 6f), new Vector3(0f, 0.35f, 0f), 2.2f);
            camera.gameObject.tag = "MainCamera";
            MakeCamera("Close-up Camera (optional)", new Vector3(2.4f, 1.7f, 4.2f), new Vector3(0f, 0.55f, 0f), 0.83f)
                .gameObject.SetActive(false);
        }

        /// <summary>按目标点建立正交相机。</summary>
        private static Camera MakeCamera(string name, Vector3 position, Vector3 target, float size)
        {
            var camera = new GameObject(name).AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
            camera.orthographic = true;
            camera.orthographicSize = size;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.085f, 0.10f, 0.13f);
            return camera;
        }
    }
}
