using System;
using System.Linq;
using ActionSequenceEditor;
using ActionSequenceEditor.Presentation;
using ActionSequenceEditor.Views.IMGUI;
using ActionSequenceEditor.Views.UIToolkit;
using MechStorm.Presentation.Actions;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace MechStorm.ActionSequence.Editor
{
    /// <summary>机兵动画片段的 IMGUI 属性面板。</summary>
    [IMGUIInspectorFor(typeof(MechAnimationClip))]
    public sealed class MechAnimationInspector : ClipPropertyInspector
    {
        internal const string Conflict = "无法匹配源长度，请先为动画留出足够空间。";
        private string _warning;

        public override void OnInspectorGUI()
        {
            ShowCommonInspector(false);
            var options = new MechAnimationSelection(target);
            using var disabled = new EditorGUI.DisabledScope(target.Locked || !Presenter.CanInput(options.Field.Id));
            var library = EditorGUILayout.Popup("动画库", options.LibraryIndex, options.Libraries);
            var key = EditorGUILayout.Popup("动画", options.KeyIndex, options.Keys);
            if (library >= 0 && library != options.LibraryIndex)
            {
                options.SelectLibrary(Presenter, options.Libraries[library]);
                _warning = null;
            }
            else if (key >= 0 && key != options.KeyIndex)
            {
                options.Select(Presenter, options.Keys[key]);
                _warning = null;
            }
            EditorGUILayout.LabelField(options.Summary);
            if (options.Clip && GUILayout.Button("匹配源动画长度"))
                _warning = Presenter.MatchSourceLength(target.Id, options.Clip.length) ? null : Conflict;
            if (_warning != null) EditorGUILayout.HelpBox(_warning, MessageType.Warning);
        }
    }

    /// <summary>机兵动画片段的 UI Toolkit 属性面板。</summary>
    [ToolkitPropertyDrawerFor(typeof(MechAnimationClip))]
    public sealed class MechAnimationDrawer : UIToolkitPropertyDrawer
    {
        public override void Populate(VisualElement root, PropertyTargetState target, PropertyPresenter presenter, Action refresh)
        {
            new PropertyFieldsView(presenter).PopulateCommon(root, target, refresh);
            var options = new MechAnimationSelection(target);
            var box = new VisualElement();
            root.Add(box);
            box.SetEnabled(!target.Locked && presenter.CanInput(options.Field.Id));
            if (options.Libraries.Length > 0)
            {
                var choices = options.Libraries.ToList();
                if (options.LibraryIndex < 0) choices.Insert(0, "请选择");
                var libraries = new PopupField<string>("动画库", choices, Math.Max(0, options.LibraryIndex)) { name = "mech-library" };
                libraries.RegisterValueChangedCallback(e => { options.SelectLibrary(presenter, e.newValue); refresh(); });
                box.Add(libraries);
            }
            if (options.Keys.Length > 0)
            {
                var keys = new PopupField<string>("动画", options.Keys.ToList(), options.KeyIndex) { name = "mech-animation" };
                keys.RegisterValueChangedCallback(e => { options.Select(presenter, e.newValue); refresh(); });
                box.Add(keys);
            }
            box.Add(new Label(options.Summary));
            if (!options.Clip) return;
            var warning = new HelpBox(MechAnimationInspector.Conflict, HelpBoxMessageType.Warning);
            box.Add(new Button(() =>
            {
                if (!presenter.CanInput(options.Field.Id)) return;
                if (presenter.MatchSourceLength(target.Id, options.Clip.length)) refresh();
                else if (warning.parent == null) box.Add(warning);
            }) { text = "匹配源动画长度", name = "mech-match-length" });
        }
    }
}
