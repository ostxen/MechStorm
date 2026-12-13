using System;
using System.Collections.Generic;
using TEngine.Extensions.PlayableAnimation;
using UnityEditor;
using UnityEngine;

namespace TEngine.Extensions.Editor.Animation
{
    internal enum AnimationValidationSeverity
    {
        Warning,
        Error
    }

    internal sealed class AnimationValidationIssue
    {
        public AnimationValidationIssue(
            AnimationValidationSeverity severity,
            string message)
        {
            Severity = severity;
            Message = message;
        }

        public AnimationValidationSeverity Severity { get; }

        public string Message { get; }
    }

    /// <summary>检查动画集合中的标识、资源引用和播放参数，返回可在 Inspector 或菜单显示的问题。</summary>
    internal static class AnimationClipCollectionValidator
    {
        public static List<AnimationValidationIssue> Validate(
            AnimationClipLibrary library)
        {
            var issues = new List<AnimationValidationIssue>();
            if (library == null)
            {
                AddError(issues, "AnimationClipLibrary 为空。");
                return issues;
            }

            var keys = new HashSet<AnimationId>();
            for (int i = 0; i < library.Entries.Count; i++)
            {
                var entry = library.Entries[i];
                if (entry == null)
                {
                    AddError(issues, $"Entries[{i}] 为空。");
                    continue;
                }

                var error = entry.BindingError();
                ValidateEntry(issues, keys, entry.Id, i, error);
            }

            return issues;
        }

        public static List<AnimationValidationIssue> Validate(
            AnimationClipCatalog catalog)
        {
            var issues = new List<AnimationValidationIssue>();
            if (catalog == null)
            {
                AddError(issues, "AnimationClipCatalog 为空。");
                return issues;
            }

            var keys = new HashSet<AnimationId>();
            for (int i = 0; i < catalog.Entries.Count; i++)
            {
                var entry = catalog.Entries[i];
                if (entry == null)
                {
                    AddError(issues, $"Entries[{i}] 为空。");
                    continue;
                }

                var error = entry.Defaults.ValidationError(entry.Id);
                ValidateEntry(issues, keys, entry.Id, i, error);
                if (string.IsNullOrWhiteSpace(entry.Location))
                {
                    AddError(
                        issues,
                        $"Entries[{i}] ({entry.Id}) 缺少 YooAsset Location。");
                }

                if (entry.PackageName != null &&
                    entry.PackageName.IndexOf('/') >= 0)
                {
                    AddWarning(
                        issues,
                        $"Entries[{i}] ({entry.Id}) 的 PackageName 看起来不是包名：{entry.PackageName}");
                }

            }

            return issues;
        }

        private static void ValidateEntry(List<AnimationValidationIssue> issues, HashSet<AnimationId> keys, AnimationId key, int index, string error)
        {
            if (error != null) AddError(issues, $"Entries[{index}] ({key})：{error}");
            if (!keys.Add(key)) AddError(issues, $"Entries[{index}] AnimationId 重复：{key}");
        }

        private static void AddError(
            List<AnimationValidationIssue> issues,
            string message)
        {
            issues.Add(new AnimationValidationIssue(
                AnimationValidationSeverity.Error,
                message));
        }

        private static void AddWarning(
            List<AnimationValidationIssue> issues,
            string message)
        {
            issues.Add(new AnimationValidationIssue(
                AnimationValidationSeverity.Warning,
                message));
        }
    }

    internal static class AnimationClipCollectionValidationMenu
    {
        [MenuItem("TEngine/Animation/Validate Selected Collection")]
        private static void ValidateSelectedCollection()
        {
            var asset = Selection.activeObject;
            var issues = Validate(asset);
            if (issues == null)
            {
                EditorUtility.DisplayDialog(
                    "Animation Validation",
                    "请选择 AnimationClipLibrary 或 AnimationClipCatalog。",
                    "OK");
                return;
            }

            var assetPath = AssetDatabase.GetAssetPath(asset);
            var errorCount = Count(
                issues,
                AnimationValidationSeverity.Error);
            var warningCount = Count(
                issues,
                AnimationValidationSeverity.Warning);
            var message = issues.Count == 0
                ? "校验通过。"
                : $"Errors: {errorCount}\nWarnings: {warningCount}\n\n" +
                  string.Join("\n", ToMessages(issues));
            Debug.Log(
                $"[PlayableAnimation] {assetPath}\n{message}",
                asset);
            EditorUtility.DisplayDialog(
                "Animation Validation",
                message,
                "OK");
        }

        [MenuItem("TEngine/Animation/Validate Selected Collection", true)]
        private static bool ValidateSelectedCollectionEnabled()
        {
            return Selection.activeObject is AnimationClipLibrary ||
                   Selection.activeObject is AnimationClipCatalog;
        }

        public static List<AnimationValidationIssue> Validate(
            UnityEngine.Object asset)
        {
            var library = asset as AnimationClipLibrary;
            if (library != null)
            {
                return AnimationClipCollectionValidator.Validate(library);
            }

            var catalog = asset as AnimationClipCatalog;
            if (catalog != null)
            {
                return AnimationClipCollectionValidator.Validate(catalog);
            }

            return null;
        }

        private static int Count(
            List<AnimationValidationIssue> issues,
            AnimationValidationSeverity severity)
        {
            var count = 0;
            for (int i = 0; i < issues.Count; i++)
            {
                if (issues[i].Severity == severity)
                {
                    count++;
                }
            }

            return count;
        }

        private static IEnumerable<string> ToMessages(
            List<AnimationValidationIssue> issues)
        {
            for (int i = 0; i < issues.Count; i++)
            {
                var prefix = issues[i].Severity ==
                    AnimationValidationSeverity.Error
                    ? "Error"
                    : "Warning";
                yield return $"[{prefix}] {issues[i].Message}";
            }
        }
    }
}
