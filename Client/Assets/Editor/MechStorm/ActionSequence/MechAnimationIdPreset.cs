using TEngine.Extensions.Editor.Animation;
using UnityEditor;

namespace MechStorm.ActionSequence.Editor
{
    /// <summary>只收录正式动作，实验场景不进入热更标识。</summary>
    public static class MechAnimationIdPreset
    {
        public const string Folder = "Assets/AssetRaw/Actor/Animations";
        public static AnimationIdGenerator Settings => new()
        {
            Folder = MechAnimationIdPreset.Folder, Namespace = "MechStorm.Runtime", ClassName = "Animations",
            OutputPath = "Assets/GameScripts/HotFix/GameLogic/MechStorm/Runtime/Animations.g.cs"
        };

        [MenuItem("MechStorm/Animation/Animation ID Preset")]
        private static void Open() => AnimationIdGeneratorWindow.ShowSettings(Settings);
    }
}
