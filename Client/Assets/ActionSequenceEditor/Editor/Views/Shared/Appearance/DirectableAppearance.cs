using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ActionSequenceEditor
{
    /// <summary>根据业务元数据解析标题图标和颜色，不缓存作者对象。</summary>
    public static class DirectableAppearance
    {
        /// <summary>按节点类型缓存已解析的图标。</summary>
        private static readonly Dictionary<Type, Texture2D> _iconDictionary = new Dictionary<Type, Texture2D>();

        /// <summary>解析节点在编辑器中显示的图标。</summary>
        public static Texture2D GetIcon(this IDirectable track) => GetIcon(track.GetType());

        /// <summary>被动标题仅持有类型身份，图标解析不要求拿到作者对象。</summary>
        public static Texture2D GetIcon(Type type)
        {
            if (_iconDictionary.TryGetValue(type, out var icon))
            {
                return icon;
            }

            var att = type.GetCustomAttribute<ShowIconAttribute>(true);

            if (att != null)
            {
                if (!string.IsNullOrEmpty(att.iconPath))
                {
                    if (att.iconPath.StartsWith("Assets/"))
                    {
                        icon = AssetDatabase.LoadAssetAtPath<Texture2D>(att.iconPath);
                    }
                    else
                    {
                        icon = Resources.Load(att.iconPath) as Texture2D;
                    }
                }

                if (icon == null && !string.IsNullOrEmpty(att.iconPath))
                {
                    icon = EditorGUIUtility.FindTexture(att.iconPath);
                }

                if (icon == null && att.fromType != null)
                {
                    icon = AssetPreview.GetMiniTypeThumbnail(att.fromType);
                }
            }

            if (icon != null)
            {
                _iconDictionary[type] = icon;
            }

            return icon;
        }

        /// <summary>取得节点显示使用的颜色。</summary>
        public static Color GetColor(this IDirectable track) => DirectableTypeInfo.For(track.GetType()).Color;
        /// <summary>取得节点的显示名称。</summary>
        public static string GetName(this IDirectable track) => DirectableTypeInfo.For(track.GetType()).Name;
    }
}