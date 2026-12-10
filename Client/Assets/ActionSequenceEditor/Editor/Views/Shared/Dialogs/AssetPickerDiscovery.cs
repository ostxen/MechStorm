using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ActionSequenceEditor.Views
{
    /// <summary>共享资源发现，不持有窗口、选择或预览Editor。</summary>
    internal static class AssetPickerDiscovery
    {
        /// <summary>资源选择器的一条候选记录。</summary>
        internal sealed class Entry
        {
            /// <summary>条目在列表中的名称和对应资源路径。</summary>
            public string name, path;
            /// <summary>资源或菜单项使用的图标。</summary>
            public Texture icon;
            /// <summary>标识目标条目的编号。</summary>
            public int id;
        }
        /// <summary>发现符合条件的视图实现。</summary>
        public static Entry[] Discover(string folder, string requiredType, List<int> allowedIds, Predicate<string> accepts)
        {
            var entries = new List<Entry>();
            if (allowedIds == null)
            {
                foreach (var guid in AssetDatabase.FindAssets("t:" + requiredType, new[] { folder }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (accepts != null && !accepts(path)) continue;
                    entries.Add(new Entry { name = RelativeName(folder, path), path = path, icon = AssetDatabase.GetCachedIcon(path) });
                }
            }
            else
            {
                foreach (var id in allowedIds)
                {
                    var path = AssetDatabase.GetAssetPath(id);
                    if (accepts != null && !accepts(path)) continue;
                    var resource = EditorUtility.InstanceIDToObject(id);
                    var subAsset = AssetDatabase.IsSubAsset(id);
                    entries.Add(new Entry { name = subAsset ? resource.name : RelativeName(folder, path), path = path, id = id,
                        icon = subAsset ? AssetPreview.GetMiniThumbnail(resource) : AssetDatabase.GetCachedIcon(path) });
                }
            }
            return entries.ToArray();
        }
        /// <summary>将资源路径转为相对于候选目录的显示名称。</summary>
        private static string RelativeName(string folder, string path) => path.Substring(folder.Length, path.LastIndexOf('.') - folder.Length);
    }
}
