using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MechStorm.Editor
{
    /// <summary>从美术资源补齐四种项目变体，不覆盖已有资产。</summary>
    internal static class WeaponPrefabAuthoring
    {
        /// <summary>角色资源根目录。</summary>
        private const string Actor = "Assets/AssetRaw/Actor";
        /// <summary>正式变体目录。</summary>
        private const string Folder = Actor + "/Weapons";
        /// <summary>项目名与素材名的对应关系。</summary>
        private static readonly (string Name, string Art)[] Models =
        {
            ("Shotgun", "Shotgun"), ("MachineGun", "GattlingGun"), ("Sniper", "PowerRifle"), ("Sword", "Sword")
        };

        /// <summary>整批检查通过后仅生成缺失项。</summary>
        [MenuItem("MechStorm/Prefab/Prepare Four Weapon Variants")]
        private static void Prepare()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("请在编辑模式下关闭预制体编辑后操作。");

            foreach (var model in Models)
            {
                var source = LoadSource(model.Art);
                var path = Target(model.Name);
                if (!source) throw new InvalidOperationException("缺少源预制体：" + model.Art);
                if (File.Exists(path) || File.Exists(path + ".meta"))
                {
                    var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (!existing || PrefabUtility.GetPrefabAssetType(existing) != PrefabAssetType.Variant || PrefabUtility.GetCorrespondingObjectFromSource(existing) != source)
                        throw new IOException("目标不是对应变体，拒绝覆盖：" + path);
                }
            }
            if (!AssetDatabase.IsValidFolder(Folder) && string.IsNullOrEmpty(AssetDatabase.CreateFolder(Actor, "Weapons")))
                throw new IOException("无法创建 " + Folder);

            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                foreach (var model in Models)
                {
                    var path = Target(model.Name);
                    if (File.Exists(path)) continue;
                    var weapon = (GameObject)PrefabUtility.InstantiatePrefab(LoadSource(model.Art), scene);
                    weapon.name = Path.GetFileNameWithoutExtension(path);
                    // 握姿属于装配实例，不写入变体。
                    var result = PrefabUtility.SaveAsPrefabAsset(weapon, path, out var saved);
                    if (!saved || PrefabUtility.GetPrefabAssetType(result) != PrefabAssetType.Variant) throw new IOException("创建失败：" + path);
                }
                Debug.Log("已核对四种变体：" + Folder);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        /// <summary>按美术命名读取源预制体。</summary>
        private static GameObject LoadSource(string art) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/PolygonMech/Prefabs/Weapons/SM_Wep_{art}_01.prefab");
        /// <summary>项目变体的统一路径。</summary>
        internal static string Target(string name) => $"{Folder}/MechWeapon_{name}_01.prefab";
    }
}
