using System;
using System.Collections.Generic;
using System.Linq;
using ActionSequenceEditor.Presentation;
using MechStorm.Presentation.Actions;
using TEngine.Extensions.PlayableAnimation;
using UnityEditor;
using UnityEngine;

namespace MechStorm.ActionSequence.Editor
{
    /// <summary>属性面板、时间轴和预览共用正式动画库索引，跨库重复键不能仅凭键读回。</summary>
    internal sealed class MechAnimationCatalog
    {
        /// <summary>仅项目资源变动时重建索引。</summary>
        private static MechAnimationCatalog _current;
        /// <summary>当前编辑环境可用的动画。</summary>
        internal static MechAnimationCatalog Current => _current ??= new MechAnimationCatalog();
        /// <summary>按业务键查找源资源。</summary>
        private readonly Dictionary<string, AnimationClip> _clips = new(StringComparer.Ordinal);
        /// <summary>下拉列表显示库名，选项值仅为业务键。</summary>
        internal readonly Dictionary<string, string[]> Libraries = new();

        static MechAnimationCatalog() => EditorApplication.projectChanged += () => _current = null;

        internal static AnimationClipLibrary[] LoadLibraries() =>
            TEngine.Extensions.Editor.Animation.AnimationIdGenerator.Scan(MechAnimationIdPreset.Folder);

        private MechAnimationCatalog()
        {
            var libraries = LoadLibraries().Where(lib => lib).ToArray();
            var entries = libraries.SelectMany(lib => lib.Entries).Where(e => e != null && e.Id.IsValid);
            foreach (var group in entries.GroupBy(e => e.Id.Value))
                if (group.Count() == 1 && group.First().Clip) _clips.Add(group.Key, group.First().Clip);
            foreach (var library in libraries)
            {
                var keys = library.Entries.Where(e => e != null && e.Id.IsValid && _clips.ContainsKey(e.Id.Value))
                    .Select(e => e.Id.Value).ToArray();
                if (keys.Length == 0) continue;
                var label = Libraries.ContainsKey(library.name) ? AssetDatabase.GetAssetPath(library) : library.name;
                Libraries.Add(label, keys);
            }
        }

        /// <summary>失效或不唯一的键不回退到默认攻击。</summary>
        internal AnimationClip Resolve(string key) => key != null && _clips.TryGetValue(key, out var clip) ? clip : null;
    }

    /// <summary>两个原生 Inspector 共用选择状态和事务入口。</summary>
    internal sealed class MechAnimationSelection
    {
        internal readonly PropertyInputState Field;
        internal readonly string[] Libraries, Keys;
        internal readonly int LibraryIndex, KeyIndex;
        internal readonly AnimationClip Clip;
        internal string Summary => Clip ? $"源动画：{Clip.length:0.######} 秒    {Clip.frameRate:0.###} FPS" : $"动画键缺失或重复：{Field.Value}";

        internal MechAnimationSelection(PropertyTargetState target)
        {
            Field = target.Fields.Single(f => f.Name == nameof(MechAnimationClip.AnimationKey));
            var key = Field.Value as string;
            var catalog = MechAnimationCatalog.Current;
            Clip = catalog.Resolve(key);
            Libraries = catalog.Libraries.Keys.ToArray();
            LibraryIndex = Array.FindIndex(Libraries, name => catalog.Libraries[name].Contains(key));
            Keys = LibraryIndex < 0 ? Array.Empty<string>() : catalog.Libraries[Libraries[LibraryIndex]];
            KeyIndex = Array.IndexOf(Keys, key);
        }

        internal void Select(PropertyPresenter presenter, string key)
        {
            if (presenter.CanInput(Field.Id) && MechAnimationCatalog.Current.Resolve(key)) presenter.Write(Field.Id, key);
        }

        internal void SelectLibrary(PropertyPresenter presenter, string library)
        {
            if (MechAnimationCatalog.Current.Libraries.TryGetValue(library, out var keys)) Select(presenter, keys[0]);
        }
    }
}
