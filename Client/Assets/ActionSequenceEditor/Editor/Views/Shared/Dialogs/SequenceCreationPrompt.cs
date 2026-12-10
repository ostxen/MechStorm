using System;
using System.Linq;
using ActionSequenceEditor.Presentation;
using UnityEditor;

namespace ActionSequenceEditor.Views
{
    /// <summary>两种控件共用输入校验和确认顺序，不复制创建规则。</summary>
    internal static class SequenceCreationPrompt
    {
        /// <summary>供用户识别的类型名。</summary>
        public static string TypeName(Type type) => type == typeof(Samples.SampleSequence) ? EditorText.FeatureSample
            : type.GetCustomAttributes(typeof(NameAttribute), false).OfType<NameAttribute>().FirstOrDefault()?.name ?? TypeDisplayName.From(type);

        /// <summary>确认本次输入并交给调用方。</summary>
        public static bool Submit(ISequenceDialogCatalog catalog, Type type, string requestedName, Func<Type, string, bool> tryCreate,
            Func<string, string> chooseNewPath = null, Func<Type, string, bool> confirmCreation = null)
        {
            string validatedName;
            try { validatedName = catalog.ValidateName(requestedName); }
            catch (ArgumentException) { throw new ArgumentException(EditorText.InvalidResourceName); }
            var path = chooseNewPath != null ? chooseNewPath(validatedName)
                : EditorUtility.SaveFilePanelInProject(EditorText.CreateSequence, validatedName, "json", EditorText.NewPathHint, catalog.DefaultSaveDirectory);
            if (string.IsNullOrEmpty(path)) return false;
            path = catalog.ValidateNewPath(path);
            var creationConfirmed = confirmCreation != null ? confirmCreation(type, path) : EditorUtility.DisplayDialog(EditorText.CreateSequence,
                string.Format(EditorText.CreateConfirmation, TypeName(type), path), EditorText.CreateAssetConfirm, EditorText.TipsCancel);
            return creationConfirmed && tryCreate(type, path);
        }
    }
}
