using System;
using System.IO;
using System.Linq;
using GameConfig.Battle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MechStorm.Editor
{
    /// <summary>按正式地图表重建机库地面，不修改战斗场景。</summary>
    internal static class HangarBoardAuthoring
    {
        /// <summary>地图表中的资源地址。</summary>
        private const string FloorName = "HangarFloor_01";
        /// <summary>正式地面预制体。</summary>
        private const string Destination = "Assets/AssetRaw/Maps/" + FloorName + ".prefab";
        /// <summary>单格原尺寸地板。</summary>
        internal const string Tile = "Assets/PolygonMech/Prefabs/Building/SM_Bld_Floor_01.prefab";

        /// <summary>按资源地址匹配唯一的地图定义。</summary>
        private static BattleMap ReadMap()
        {
            var bytes = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/AssetRaw/Configs/bytes/battle_tbbattlemap.bytes");
            var maps = new TbBattleMap(new Luban.ByteBuf(bytes.bytes));
            return maps.DataList.Single(map => map.PrefabAddress == FloorName);
        }

        /// <summary>先核对表中尺寸与原始网格，再确认覆盖。</summary>
        [MenuItem("MechStorm/Map/Rebuild HangarFloor_01")]
        private static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("请在编辑模式下关闭预制体编辑后重建地图。");
            var map = ReadMap();
            var tile = AssetDatabase.LoadAssetAtPath<GameObject>(Tile);
            var bounds = tile.GetComponent<MeshFilter>().sharedMesh.bounds;
            if (map.BoardWidth <= 0 || map.BoardHeight <= 0 || !(map.CellSize > 0) ||
                !Mathf.Approximately(bounds.size.x, map.CellSize) || !Mathf.Approximately(bounds.size.z, map.CellSize))
                throw new InvalidOperationException($"地图 {map.BoardWidth}×{map.BoardHeight}、格宽 {map.CellSize} 与地板 {bounds.size.x}×{bounds.size.z} 不匹配。");
            if (File.Exists(Destination) && !EditorUtility.DisplayDialog("重建关卡地面",
                $"用 {map.BoardWidth}×{map.BoardHeight} 块原尺寸地板替换 {FloorName} 的全部内容？不会修改战斗场景。", "覆盖地面", "取消")) return;

            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject(FloorName);
                SceneManager.MoveGameObjectToScene(root, scene);
                BuildFloor(root, tile, map.BoardWidth, map.BoardHeight, map.CellSize);
                if (!PrefabUtility.SaveAsPrefabAsset(root, Destination)) throw new IOException("无法保存 " + Destination);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        /// <summary>地板顶面与棋盘原点对齐，只保留整板点选碰撞体。</summary>
        private static void BuildFloor(GameObject root, GameObject tile, int width, int height, float cellSize)
        {
            var bounds = tile.GetComponent<MeshFilter>().sharedMesh.bounds;
            var pivotOffset = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            var board = root.AddComponent<BoxCollider>();
            board.center = new Vector3(0f, -0.1f, 0f);
            board.size = new Vector3(width * cellSize, 0.2f, height * cellSize);
            for (int z = 0; z < height; z++)
            for (int x = 0; x < width; x++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(tile, root.transform);
                go.name = $"Floor_{x:00}_{z:00}";
                go.transform.localScale = Vector3.one;
                go.transform.localPosition = new Vector3(x + 0.5f - width / 2f, 0, z + 0.5f - height / 2f) * cellSize - pivotOffset;
                PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
                var collider = go.GetComponent<BoxCollider>();
                if (collider) UnityEngine.Object.DestroyImmediate(collider);
            }
        }
    }
}
