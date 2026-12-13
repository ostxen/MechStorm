using System;
using System.IO;
using System.Linq;
using TEngine.Extensions.PlayableAnimation;
using UnityEditor;
using UnityEngine;

namespace MechStorm.Editor
{
    internal static class CommonAnimationAuthoring
    {
        private const string Root = "Assets/AssetRaw/Actor/Animations";
        private const string Folder = Root + "/Common";
        private const string LibraryPath = Folder + "/MechCommonClips.asset";
        private const string Source = "Assets/ModularRPGHeroesPolyArt/Animations/NoWeapon/";
        private static readonly (string key, string source, WrapMode mode)[] Actions =
        {
            ("Idle", "StandingIdle_noWeapon", WrapMode.Loop), ("Walk", "NormalWalk_noWeapon", WrapMode.Loop),
            ("Run", "NormalRun_noWeapon", WrapMode.Loop), ("Hit", "GetHit_noWeapon", WrapMode.Once),
            ("Death", "Die_noWeapon", WrapMode.Once)
        };

        [MenuItem("MechStorm/Animation/Create Common Mech Library")]
        private static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Run in Edit Mode after compilation.");
            if (File.Exists(LibraryPath)) throw new IOException("Library already exists: " + LibraryPath);
            var sources = new AnimationClip[Actions.Length];
            for (int i = 0; i < Actions.Length; i++)
            {
                var action = Actions[i];
                if (File.Exists(ClipPath(action.key))) throw new IOException("Clip already exists: " + ClipPath(action.key));
                sources[i] = AssetDatabase.LoadAllAssetsAtPath(Source + action.source + ".fbx").OfType<AnimationClip>()
                    .Single(c => c.name == action.source && c.humanMotion && c.isLooping == (action.mode == WrapMode.Loop));
            }
            if (!AssetDatabase.IsValidFolder(Folder) && string.IsNullOrEmpty(AssetDatabase.CreateFolder(Root, "Common"))) throw new IOException(Folder);
            var library = ScriptableObject.CreateInstance<AnimationClipLibrary>();
            var serialized = new SerializedObject(library);
            var entries = serialized.FindProperty("_entries");
            entries.arraySize = Actions.Length;
            for (int i = 0; i < Actions.Length; i++)
            {
                var action = Actions[i];
                var clip = UnityEngine.Object.Instantiate(sources[i]);
                clip.hideFlags = HideFlags.None;
                clip.name = "MechCommon_" + action.key;
                AssetDatabase.CreateAsset(clip, ClipPath(action.key));
                var entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_animationId").stringValue = "Common." + action.key;
                entry.FindPropertyRelative("_clip").objectReferenceValue = clip;
                var defaults = entry.FindPropertyRelative("_defaults");
                defaults.FindPropertyRelative("WrapMode").intValue = (int)action.mode;
                defaults.FindPropertyRelative("Speed").floatValue = 1f;
                defaults.FindPropertyRelative("RestartOnPlay").boolValue = action.mode == WrapMode.Once;
                defaults.FindPropertyRelative("FadeDuration").floatValue = action.key switch
                {
                    "Idle" => .2f, "Walk" => .18f, "Hit" => .05f, "Death" => .1f, _ => .15f
                };
                defaults.FindPropertyRelative("FadeCurve").intValue = (int)(action.mode == WrapMode.Loop
                    ? AnimationFadeCurve.SmoothStep : AnimationFadeCurve.Linear);
                var rules = defaults.FindPropertyRelative("TransitionRules");
                rules.ClearArray();
                if (action.key == "Idle") SetTransition(rules, "Common.Run", .25f);
                if (action.key == "Run") SetTransition(rules, "Common.Walk", .1f);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(library, LibraryPath);
            Debug.Log("Created " + LibraryPath);
        }

        private static string ClipPath(string key) => Folder + "/MechCommon_" + key + ".anim";
        private static void SetTransition(SerializedProperty rules, string fromKey, float duration)
        {
            rules.arraySize = 1;
            var rule = rules.GetArrayElementAtIndex(0);
            rule.FindPropertyRelative("_fromId").stringValue = fromKey;
            rule.FindPropertyRelative("FadeDuration").floatValue = duration;
            rule.FindPropertyRelative("FadeCurve").intValue = (int)AnimationFadeCurve.SmoothStep;
        }
    }
}
