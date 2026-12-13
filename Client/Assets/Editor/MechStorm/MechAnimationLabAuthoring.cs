using System;
using System.IO;
using System.Linq;
using UnityEditor;
using MechStorm.AnimationLab;
using TEngine.Extensions.PlayableAnimation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MechStorm.Editor
{
    internal static class MechAnimationLabAuthoring
    {
        private const string Folder = "Assets/Scenes/MechAnimationLab";
        private const string ScenePath = Folder + "/MechAnimationLab.unity";
        private const string LibraryPath = Folder + "/MechAnimationLabClips.asset";
        private const string Pack = "Assets/PolygonMech/Prefabs/";
        private const float Scale = 0.2f;
        private const int BoardRadius = 2;

        [MenuItem("MechStorm/Animation/Create Mech Animation Lab")]
        private static void CreateFromMenu() => CreateLab();

        [MenuItem("MechStorm/Animation/Migrate Open Lab to Playables")]
        private static void MigrateOpenLab()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || scene.path != ScenePath || scene.isDirty)
                throw new InvalidOperationException("Open the clean animation lab in Edit Mode before migrating.");

            var actor = scene.GetRootGameObjects().Single(root => root.name == "SM_Veh_Mech_01");
            var animator = actor.GetComponentInChildren<Animator>();
            if (animator.GetComponent<PlayableAnimationController>() != null ||
                AssetDatabase.GetAssetPath(animator.runtimeAnimatorController) != Folder + "/MechAnimationLab.controller")
                throw new InvalidOperationException("The original lab controller was not found, or the lab is already migrated.");

            ConfigureActor(animator, CreateLibrary(LoadClips()));
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException($"Could not save {ScenePath}.");
        }

        private static void RequireNewAsset(string path)
        {
            if (File.Exists(path) || File.Exists(path + ".meta") || AssetDatabase.LoadMainAssetAtPath(path) != null)
                throw new InvalidOperationException($"Will not overwrite {path}.");
        }

        private static AnimationClip[] LoadClips() =>
            new[] { "idle_emptyhands", "idle_gunMiddle_ar", "walk_gunMiddle_ar", "shoot_single_ar" }
                .Select(name => AssetDatabase.LoadAllAssetsAtPath($"Assets/SciFiHeroPBR/Animations/{name}.fbx")
                    .OfType<AnimationClip>().Single(clip => clip.name == name && clip.humanMotion)).ToArray();

        private static GameObject RequirePrefab(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path)
            ?? throw new InvalidOperationException($"Missing lab dependency: {path}");

        private static void CreateLab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("The animation lab requires an idle, stopped Editor.");
            RequireNewAsset(ScenePath);
            var mech = RequirePrefab(Pack + "Vehicles/SM_Veh_Mech_01.prefab");
            var tiles = Enumerable.Range(1, 4).Select(i => RequirePrefab(Pack + $"Building/SM_Bld_Floor_0{i}.prefab")).ToArray();
            var clips = LoadClips();
            if (!AssetDatabase.IsValidFolder(Folder) && string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets/Scenes", "MechAnimationLab")))
                throw new InvalidOperationException($"Could not create {Folder}.");

            var library = CreateLibrary(clips);
            var original = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                BuildFloor(tiles);
                var actor = (GameObject)PrefabUtility.InstantiatePrefab(mech, scene);
                actor.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                actor.transform.localScale = Vector3.one * Scale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(actor.transform);
                ConfigureActor(actor.GetComponentInChildren<Animator>(), library);
                BuildView();
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new InvalidOperationException($"Could not save {ScenePath}.");
            }
            finally
            {
                SceneManager.SetActiveScene(original);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static AnimationClipLibrary CreateLibrary(AnimationClip[] clips)
        {
            RequireNewAsset(LibraryPath);
            var keys = new[] { MechAnimationLabPlayer.EmptyIdle, MechAnimationLabPlayer.ArmedIdle, MechAnimationLabPlayer.ArmedWalk, MechAnimationLabPlayer.Shot };
            var library = ScriptableObject.CreateInstance<AnimationClipLibrary>();
            var serialized = new SerializedObject(library);
            var entries = serialized.FindProperty("_entries");
            entries.arraySize = keys.Length;
            for (var i = 0; i < keys.Length; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_animationId").stringValue = keys[i].Value;
                entry.FindPropertyRelative("_clip").objectReferenceValue = clips[i];
                var defaults = entry.FindPropertyRelative("_defaults");
                bool shot = keys[i] == MechAnimationLabPlayer.Shot;
                defaults.FindPropertyRelative("WrapMode").intValue = (int)(shot ? WrapMode.Once : WrapMode.Loop);
                defaults.FindPropertyRelative("Speed").floatValue = 1f;
                defaults.FindPropertyRelative("RestartOnPlay").boolValue = shot;
                defaults.FindPropertyRelative("FadeDuration").floatValue = .1f;
                defaults.FindPropertyRelative("FadeCurve").intValue = (int)AnimationFadeCurve.Linear;
                defaults.FindPropertyRelative("TransitionRules").ClearArray();
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(library, LibraryPath);
            return library;
        }

        private static void ConfigureActor(Animator animator, AnimationClipLibrary library)
        {
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            var player = animator.gameObject.AddComponent<PlayableAnimationController>();
            var serialized = new SerializedObject(player);
            serialized.FindProperty("_library").objectReferenceValue = library;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            animator.gameObject.AddComponent<MechAnimationLabPlayer>();
        }

        private static void BuildFloor(GameObject[] tiles)
        {
            var floor = new GameObject("PolygonMech Floor (5 x 5)").transform;
            for (var z = -BoardRadius; z <= BoardRadius; z++)
            for (var x = -BoardRadius; x <= BoardRadius; x++)
            {
                var variant = z == -BoardRadius ? (x + BoardRadius) % tiles.Length : (x == 0 && z == 0 ? 0 : 1);
                var tile = (GameObject)PrefabUtility.InstantiatePrefab(tiles[variant], floor);
                var bounds = tiles[variant].GetComponent<MeshFilter>().sharedMesh.bounds;
                tile.name = $"Floor {x:+0;-0;0},{z:+0;-0;0} ({variant + 1:00})";
                tile.transform.localScale = Vector3.one * Scale;
                // Source pivots are at a corner, not at the walkable surface center.
                tile.transform.localPosition = new Vector3(x, 0, z) - new Vector3(bounds.center.x, bounds.max.y, bounds.center.z) * Scale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(tile.transform);
            }
        }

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
