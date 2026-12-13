using System;
using System.IO;
using System.Linq;
using TEngine.Extensions.PlayableAnimation;
using UnityEditor;
using UnityEngine;

namespace MechStorm.Editor
{
    internal static class WeaponAnimationAssetMigration
    {
        private const string Lab = "Assets/Scenes/MechAnimationLab";
        private const string Root = "Assets/AssetRaw/Actor/Animations";
        private static readonly string[] Weapons = { "Shotgun", "MachineGun", "Sniper", "DualSword" };

        [MenuItem("MechStorm/Animation/Migrate Four Weapon Libraries")]
        private static void Migrate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Run in Edit Mode after compilation.");

            // Preflight all four libraries before modifying any of them.
            foreach (var weapon in Weapons)
            {
                string old = LibraryPath(Lab, weapon), target = LibraryPath(Root + "/" + weapon, weapon);
                if (File.Exists(old) == File.Exists(target))
                    throw new InvalidOperationException("Expected exactly one library: " + old + " or " + target);
                var library = AssetDatabase.LoadAssetAtPath<AnimationClipLibrary>(File.Exists(old) ? old : target);
                if (!library || library.Entries.Count != (weapon == "DualSword" ? 2 : 4) || library.Entries.Select(e => e.Id.Value).Distinct().Count() != library.Entries.Count)
                    throw new InvalidOperationException("Unexpected library entries: " + weapon);
                foreach (var entry in library.Entries)
                {
                    var clip = entry.Clip;
                    if (!clip || !clip.humanMotion || !entry.Id.Value.StartsWith(weapon + ".", StringComparison.Ordinal))
                        throw new InvalidOperationException("Invalid weapon animation: " + entry.Id.Value);
                    var source = AssetDatabase.GetAssetPath(clip);
                    var path = ClipPath(weapon, entry);
                    if (source != path && (!source.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) || File.Exists(path)))
                        throw new InvalidOperationException("Refusing to overwrite or replace unexpected clip: " + path);
                }
            }

            EnsureFolder(Root);
            foreach (var weapon in Weapons)
            {
                var folder = Root + "/" + weapon;
                EnsureFolder(folder);
                var old = LibraryPath(Lab, weapon);
                var target = LibraryPath(folder, weapon);
                if (File.Exists(old))
                {
                    var error = AssetDatabase.MoveAsset(old, target);
                    if (!string.IsNullOrEmpty(error)) throw new IOException(error);
                }
                var library = AssetDatabase.LoadAssetAtPath<AnimationClipLibrary>(target);
                var serialized = new SerializedObject(library);
                var entries = serialized.FindProperty("_entries");
                for (var i = 0; i < library.Entries.Count; i++)
                {
                    var entry = library.Entries[i];
                    var path = ClipPath(weapon, entry);
                    if (AssetDatabase.GetAssetPath(entry.Clip) == path) continue;
                    var clip = UnityEngine.Object.Instantiate(entry.Clip);
                    clip.hideFlags = HideFlags.None;
                    clip.name = Path.GetFileNameWithoutExtension(path);
                    AssetDatabase.CreateAsset(clip, path);
                    entries.GetArrayElementAtIndex(i).FindPropertyRelative("_clip").objectReferenceValue = clip;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.SaveAssetIfDirty(library);
                }
            }
            Debug.Log("Four weapon libraries and 14 standalone clips are in " + Root);
        }

        private static string LibraryPath(string folder, string weapon) => folder + "/Mech" + weapon + "Clips.asset";
        private static string ClipPath(string weapon, AnimationClipConfig entry) => Root + "/" + weapon + "/Mech" + entry.Id.Value.Replace('.', '_') + ".anim";

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var split = path.LastIndexOf('/');
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(path.Substring(0, split), path.Substring(split + 1))))
                throw new IOException("Failed to create " + path);
        }
    }
}
