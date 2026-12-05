using System;
using System.IO;
using System.Linq;
using MechStorm.Presentation.Board;
using MechStorm.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MechStorm.Editor
{
    internal static class BattleGridOverlayStyleInstallation
    {
        private const string Folder = "Assets/AssetRaw/PresentationConfig";
        private const string StyleName = "DefaultBattleGridOverlayStyle.asset";
        private const string StylePath = Folder + "/" + StyleName;
        private const string LegacyPath = "Assets/Scenes/" + StyleName;
        private const string ScenePath = "Assets/Scenes/Battle.unity";

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(Folder) && string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets/AssetRaw", "PresentationConfig")))
                throw new IOException("无法创建目录：" + Folder);
        }

        private static void MigrateExistingStyle()
        {
            if (!File.Exists(LegacyPath)) return;
            if (!AssetDatabase.LoadAssetAtPath<BattleGridOverlayStyle>(LegacyPath) || File.Exists(StylePath))
                throw new IOException("旧资产类型不符或目标路径已被占用，未移动任何资产。");
            EnsureFolder();
            string error = AssetDatabase.MoveAsset(LegacyPath, StylePath);
            if (!string.IsNullOrEmpty(error)) throw new IOException(error);
        }

        [MenuItem("MechStorm/Map/Install Battle Grid Overlay Style")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("请在非 Prefab 编辑模式执行。");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                if (scene.isDirty) throw new InvalidOperationException("请先处理 Battle 场景的未保存修改。");
                var bindings = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<BattleSceneBindings>(true)).Single();
                MigrateExistingStyle();
                if (bindings.GridOverlayStyle) { Selection.activeObject = bindings.GridOverlayStyle; return; }
                var style = AssetDatabase.LoadAssetAtPath<BattleGridOverlayStyle>(StylePath);
                if (!style)
                {
                    if (File.Exists(StylePath)) throw new IOException("样式路径已被其他资产占用：" + StylePath);
                    EnsureFolder();
                    style = ScriptableObject.CreateInstance<BattleGridOverlayStyle>();
                    AssetDatabase.CreateAsset(style, StylePath);
                }
                var serialized = new SerializedObject(bindings);
                serialized.FindProperty("_gridOverlayStyle").objectReferenceValue = style;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
                Selection.activeObject = style;
                Debug.Log("Battle 已绑定地格样式：" + StylePath);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
