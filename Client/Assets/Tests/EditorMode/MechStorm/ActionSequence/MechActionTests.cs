using System.IO;
using System.Linq;
using ActionSequenceEditor;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Composition;
using ActionSequenceEditor.Infrastructure;
using ActionSequenceEditor.Presentation;
using UnityEngine.UIElements;
using MechStorm.ActionSequence.Editor;
using MechStorm.Presentation.Actions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MechStorm.ActionSequence.Tests
{
    /// <summary>用项目真实资源及隔离的编辑会话验证双剑动作标定。</summary>
    public sealed class MechActionTests
    {
        [Test]
        public void H7_OptionalGeneratorValidatesSelectedLibrariesAndSafeOutput()
        {
            var settings = MechAnimationIdPreset.Settings;
            var window = ScriptableObject.CreateInstance<TEngine.Extensions.Editor.Animation.AnimationIdGeneratorWindow>();
            try
            {
                window.Show();
                using var serialized = new SerializedObject(window);
                var fields = serialized.FindProperty("_settings");
                Assert.NotNull(fields.FindPropertyRelative("Libraries"));
                Assert.NotNull(fields.FindPropertyRelative("Folder"));
                Assert.AreEqual("Animations", fields.FindPropertyRelative("ClassName").stringValue);
            }
            finally { window.Close(); }
            var libraries = TEngine.Extensions.Editor.Animation.AnimationIdGenerator.Scan(settings.Folder);
            Assert.AreEqual(5, libraries.Length);
            settings.Libraries = libraries;
            Assert.False(settings.Generate(validateOnly: true));
            settings.Folder = null;
            Assert.False(settings.Generate(validateOnly: true));
            settings.Namespace = "Sample.Runtime";
            settings.ClassName = "Moves";
            StringAssert.Contains("namespace Sample.Runtime", settings.BuildSource());
            StringAssert.Contains("public static class Moves", settings.BuildSource());
            Assert.Throws<InvalidDataException>(() => settings.Render(new[] { "Moves.Idle" }));
            foreach (string path in new[] { "Assets/../Moves.g.cs", "Assets/Test.cs", "Packages/Moves.g.cs" })
            {
                settings.OutputPath = path;
                Assert.Throws<InvalidDataException>(() => settings.Generate(validateOnly: true));
            }
            settings.Namespace = "class";
            Assert.Throws<InvalidDataException>(() => settings.BuildSource());
            settings.Namespace = "Example";
            settings.Libraries = new TEngine.Extensions.PlayableAnimation.AnimationClipLibrary[] { null };
            Assert.Throws<InvalidDataException>(() => settings.BuildSource());
            settings.Libraries = System.Array.Empty<TEngine.Extensions.PlayableAnimation.AnimationClipLibrary>();
            Assert.Throws<InvalidDataException>(() => settings.BuildSource());
        }

        [Test]
        public void AnimationIdsMatchProductionLibraries()
        {
            string actual = File.ReadAllText(MechAnimationIdPreset.Settings.OutputPath).Replace("\r\n", "\n");
            Assert.AreEqual(MechAnimationIdPreset.Settings.BuildSource(), actual, "请执行 TEngine/Animation/Generate Animation IDs");
            StringAssert.Contains("class Common", actual);
            StringAssert.Contains("Common.Run", actual);
            StringAssert.Contains(MechAnimationClip.Attack, actual);
            StringAssert.DoesNotContain("Idle.Empty", actual);
        }

        [Test]
        public void AnimationIdGenerationIsOrderedAndRejectsInvalidMembers()
        {
            var ids = new[] { "Test.Run", "Test.Idle", "Other.Walk" };
            Assert.AreEqual(MechAnimationIdPreset.Settings.Render(ids), MechAnimationIdPreset.Settings.Render(ids.Reverse()));
            Assert.Throws<InvalidDataException>(() => MechAnimationIdPreset.Settings.Render(new[] { "Test.Run", "Test.Run" }));
            Assert.Throws<InvalidDataException>(() => MechAnimationIdPreset.Settings.Render(new[] { "Test.Run-01" }));
            Assert.Throws<InvalidDataException>(() => MechAnimationIdPreset.Settings.Render(new[] { "Test.Test" }));
        }

        [Test]
        public void SelectedEventTrackReceivesHitWithoutChangingOtherTracks()
        {
            var session = SequenceComposition.Create();
            using var composition = new EditorComposition(session);
            using var binding = composition.CreateBinding(this, () => { }, () => { }, new EditorViewRegistry(), SettingsSessionComposition.Create());
            var sequence = new MechActionSequence();
            session.Open(new SequenceOpenData(sequence));
            var first = sequence.AllTracks.OfType<MechEventTrack>().Single();
            var editing = new StructureEditing(session, () => System.Array.Empty<IDirectable>());
            Assert.That(editing.CreateOperation(sequence, typeof(MechAnimationTrack)).CanExecute(out _), Is.False);
            var second = (MechEventTrack)editing.Create(sequence, typeof(MechEventTrack));
            var context = binding.Extensions;
            Assert.That(context.AddPoint<MechEventTrack, HitMarker>(.3f), Is.Not.Null);
            binding.Select(second);
            Assert.That(context.AddPoint<MechEventTrack, HitMarker>(.3f), Is.Null);
            Assert.That(first.Clips, Is.Empty);
            binding.Select(second.Clips.Single());
            Assert.That(context.AddPoint<MechEventTrack, HitMarker>(.6f), Is.Null);
            binding.Select(first);
            Assert.That(context.AddPoint<MechEventTrack, HitMarker>(.3f), Is.Null);
            first.IsLocked = true;
            Assert.That(context.AddPoint<MechEventTrack, HitMarker>(.4f), Is.Not.Null);
            var restored = SequenceJsonCodec.Decode(SequenceJsonCodec.CreateSaveSnapshot(sequence));
            Assert.That(restored.AllTracks.OfType<MechEventTrack>().Select(t => t.Clips.Count), Is.EqualTo(new[] { 1, 2 }));
        }

        /// <summary>使用已挂载的原生控件验证跨库选择及时间轴相邻片段保护。</summary>
        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator AnimationPickerUsesLibraryKeysAndProtectsFollowingClip()
        {
            var window = ScriptableObject.CreateInstance<MechActionPreviewWindow>();
            try
            {
                window.ShowUtility();
                yield return null;
                CheckPicker(window.rootVisualElement);
            }
            finally { window.Close(); }
        }

        /// <summary>未挂载到面板的 PopupField 赋值不会派发变更事件。</summary>
        private static void CheckPicker(VisualElement panelRoot)
        {
            var session = SequenceComposition.Create();
            using var composition = new EditorComposition(session);
            using var binding = composition.CreateBinding(panelRoot, () => { }, () => { }, new EditorViewRegistry(), SettingsSessionComposition.Create());
            var sequence = new MechActionSequence();
            session.Open(new SequenceOpenData(sequence));
            var track = sequence.AllTracks.First();
            var clip = (MechAnimationClip)track.Clips.Single();
            binding.Select(clip);
            var presenter = binding.Properties;
            Assert.That(CustomViewFactory.CreateIMGUIInspector(typeof(MechAnimationClip)), Is.TypeOf<MechAnimationInspector>());
            VisualElement Panel()
            {
                panelRoot.Clear();
                var root = new VisualElement();
                panelRoot.Add(root);
                new ActionSequenceEditor.Views.UIToolkit.PropertyFieldsView(presenter).Populate(root, presenter.CaptureSelectionTarget(), () => { });
                return root;
            }
            var panel = Panel();
            Assert.That(panel.Q("timeline-clip-length"), Is.Not.Null);
            var keys = panel.Q<PopupField<string>>("mech-animation");
            Assert.That(keys.value, Is.EqualTo("DualSword.Attack01"));
            Assert.That(keys.panel, Is.Not.Null);
            Assert.That(keys.enabledInHierarchy, Is.True);
            Assert.That(keys.choices, Does.Contain("DualSword.Idle"));
            keys.value = "DualSword.Idle";
            Assert.That(clip.AnimationKey, Is.EqualTo("DualSword.Idle"));
            Panel().Q<PopupField<string>>("mech-library").value = "MechCommonClips";
            Panel().Q<PopupField<string>>("mech-animation").value = "Common.Run";
            Assert.That(clip.AnimationKey, Is.EqualTo("Common.Run"));
            Assert.That(clip.Length, Is.EqualTo(1f));
            using var preview = new MechActionPreview(clip.AnimationKey, "MechUnit_02", "无配装");
            Assert.That(presenter.MatchSourceLength(presenter.CaptureSelectionTarget().Id, preview.Duration), Is.True);
            Assert.That(clip.Length, Is.EqualTo(preview.Duration).Within(.00001f));
            Assert.That(binding.Playback.Frames.Rate, Is.EqualTo(preview.FrameRate));
            new StructureEditing(session, () => System.Array.Empty<IDirectable>()).Create(track, typeof(MechAnimationClip), clip.EndTime);
            Assert.That(presenter.MatchSourceLength(presenter.CaptureTarget(clip).Id, preview.Duration + 1), Is.False);
            binding.Extensions.Seek(clip.EndTime);
            var active = MechActionPreview.ActiveClip(binding.Extensions.Capture());
            Assert.That(active.Field<string>(nameof(MechAnimationClip.AnimationKey)), Is.EqualTo(MechAnimationClip.Attack));
            var json = SequenceJsonCodec.CreateSaveSnapshot(sequence);
            Assert.That(json, Does.Not.Contain("Assets/").And.Not.Contain("MechUnit_02"));
            var saved = SequenceJsonCodec.Decode(json).AllTracks.First().Clips.Cast<MechAnimationClip>();
            Assert.That(saved.Select(c => c.AnimationKey), Is.EqualTo(new[] { "Common.Run", MechAnimationClip.Attack }));
        }

        /// <summary>两个真实窗口共享播放头，帧输入、键盘和刻度使用源帧率。</summary>
        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator MainTimelineControlsFollowSourceFrames()
        {
            var session = SequenceComposition.Create();
            using var composition = new EditorComposition(session);
            var views = new EditorViewRegistry();
            var settings = SettingsSessionComposition.Create();
            WindowBinding Bind(object owner, System.Action repaint, System.Action changed) => composition.CreateBinding(owner, repaint, changed, views, settings);
            var sequence = new MechActionSequence();
            sequence.AllTracks.First().Clips.Single().StartTime = .25f;
            sequence.Validate();
            session.Open(new SequenceOpenData(sequence));
            var im = ScriptableObject.CreateInstance<ActionSequenceEditor.Views.IMGUI.ActionSequenceEditorWindow>();
            var ui = ScriptableObject.CreateInstance<ActionSequenceEditor.Views.UIToolkit.ActionSequenceEditorWindow>();
            try
            {
                im.Bind(Bind); ui.Bind(Bind);
                im.position = new Rect(40, 40, 810, 320); ui.position = new Rect(60, 380, 810, 320);
                im.ShowUtility(); ui.ShowUtility();
                var root = ui.rootVisualElement;
                var picker = root.Q<UnityEditor.UIElements.ToolbarButton>("timeline-document-picker");
                var extension = root.Q("timeline-tool-bar-extension");
                for (var i = 0; i < 60 && !(extension.worldBound.width > 30); ++i) yield return null;
                Assert.That(picker.text, Is.EqualTo("机兵动作序列"));
                var menu = ui.Canvas.Presenter.GroupMenu();
                Assert.That(menu.Any(item => item.Enabled && item.Text == "动作事件"), Is.True);
                Assert.That(menu.Any(item => !item.Enabled && item.Text == "机兵动画（已存在）"), Is.True);
                Assert.That(extension.ElementAt(0).worldBound.xMin - picker.worldBound.xMax, Is.GreaterThanOrEqualTo(8));
                Assert.That(picker.resolvedStyle.paddingRight, Is.GreaterThanOrEqualTo(20));
                Assert.That(picker.worldBound.width, Is.GreaterThanOrEqualTo(160));
                const string path = "Assets/MechActionSequence.json";
                session.Open(new SequenceOpenData(sequence, path));
                for (var i = 0; i < 60 && picker.text != "MechActionSequence"; ++i) yield return null;
                Assert.That(picker.text, Is.EqualTo("MechActionSequence"));
                Assert.That(picker.tooltip, Does.Contain(path));
                Assert.That(picker.Q<Image>("timeline-document-icon").image, Is.Not.Null);
                var dirty = picker.Q<Label>("timeline-document-dirty");
                Assert.That(dirty.style.display.value, Is.EqualTo(DisplayStyle.None));
                session.Edit("Rename event track", () => sequence.AllTracks.Last().Name = "测试轨道");
                for (var i = 0; i < 60 && dirty.style.display.value != DisplayStyle.Flex; ++i) yield return null;
                Assert.That(dirty.style.display.value, Is.EqualTo(DisplayStyle.Flex));
                ui.position = new Rect(60, 380, 550, 320);
                for (var i = 0; i < 60 && ui.rootVisualElement.worldBound.width > 560; ++i) yield return null;
                yield return null;
                Assert.That(root.Q("timeline-last-save").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                Assert.That(extension.worldBound.xMin, Is.GreaterThanOrEqualTo(picker.worldBound.xMax));
                ui.position = new Rect(60, 380, 1024, 320);
                for (var i = 0; i < 60 && picker.worldBound.width < 199; ++i) yield return null;
                Assert.That(picker.worldBound.width, Is.GreaterThanOrEqualTo(199));
                Assert.That(picker.isElided, Is.False);
                session.Open(new SequenceOpenData(sequence));
                for (var i = 0; i < 60 && dirty.style.display.value != DisplayStyle.None; ++i) yield return null;
                Assert.That(dirty.style.display.value, Is.EqualTo(DisplayStyle.None));
                im.Playback.Seek(.25f);
                Assert.That(ui.Playback.Frames.Rate, Is.EqualTo(30));
                root.Q<IntegerField>("timeline-frame").value = 13;
                Assert.That(im.Playback.Time, Is.EqualTo(.25f + 13f / 30f).Within(.000001f));
                im.SendEvent(Event.KeyboardEvent("right"));
                Assert.That(ui.Playback.Time, Is.EqualTo(.25f + 14f / 30f).Within(.000001f));
                ui.Focus();
                ui.Canvas.Focus();
                using (var key = KeyDownEvent.GetPooled('\0', KeyCode.LeftArrow, EventModifiers.None))
                {
                    key.target = ui.Canvas;
                    ui.Canvas.SendEvent(key);
                }
                Assert.That(im.Playback.Time, Is.EqualTo(.25f + 13f / 30f).Within(.000001f));
                ui.Playback.Shortcut(KeyCode.Space);
                Assert.That(im.Playback.Playing, Is.True);
                im.Playback.Shortcut(KeyCode.Space);
                Assert.That(ui.Playback.Paused, Is.True);
                ui.Playback.ShowFrames = true;
                var ticks = ui.Playback.Ruler(1800, new float[] { .1f, .5f, 1, 5 });
                Assert.That(ticks.origin, Is.EqualTo(.25f));
                Assert.That(ticks.major, Is.EqualTo(1f / 30f).Within(.000001f));
                ui.Playback.SeekFrame(100);
                Assert.That(im.Playback.Time, Is.EqualTo(1.25f));
                im.Playback.Invoke(PlaybackIntent.Next);
                Assert.That(im.Playback.Time, Is.EqualTo(1.25f));
                yield return null;
            }
            finally { ui.Close(); im.Close(); }
        }

        /// <summary>实际打开独立视口，绘制动作、切换文档并检查副本释放。</summary>
        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator PreviewWindowFollowsDocumentAndCloses()
        {
            var session = SequenceComposition.Create();
            using var composition = new EditorComposition(session);
            using var binding = composition.CreateBinding(this, () => { }, () => { }, new EditorViewRegistry(), SettingsSessionComposition.Create());
            session.Open(new SequenceOpenData(new MechActionSequence()));
            var window = ScriptableObject.CreateInstance<MechActionPreviewWindow>();
            try
            {
                window.position = new Rect(80, 80, 520, 440);
                window.Bind(binding.Extensions);
                window.ShowUtility();
                for (var i = 0; i < 60 && !window.PreviewAnimator; i++) yield return null;
                var model = window.PreviewAnimator;
                Assert.That(model, Is.Not.Null);
                var hand = model.GetBoneTransform(HumanBodyBones.RightHand);
                var start = hand.rotation;
                binding.Extensions.Seek(.45f);
                for (var i = 0; i < 60 && Quaternion.Angle(start, hand.rotation) < 1f; i++) yield return null;
                Assert.That(Quaternion.Angle(start, hand.rotation), Is.GreaterThan(1f));
                session.Open(new SequenceOpenData(new ActionSequenceEditor.Model.BasicSequence()));
                for (var i = 0; i < 60 && model; i++) yield return null;
                Assert.That(model == null, Is.True);
            }
            finally { window.Close(); }
        }

        /// <summary>验证新建预置及两种宿主的注册。</summary>
        [Test]
        public void CreateMechSequenceWithBothToolBars()
        {
            var type = typeof(MechActionSequence);
            Assert.That(new SequenceDialogCatalog().CreationTypes(), Does.Contain(type));
            var sequence = new SequenceFactory().Create(type);
            Assert.That(sequence.Length, Is.EqualTo(1f).Within(.00001f));
            Assert.That(sequence.RangeMax, Is.EqualTo(sequence.Length));
            Assert.That(sequence.RootContainers.Select(t => t.GetType()), Is.EqualTo(new[] { typeof(MechAnimationTrack), typeof(MechEventTrack) }));
            Assert.That(sequence.AllTracks.Last().Clips, Is.Empty);
            Assert.That(CustomViewFactory.CreateIMGUIToolBar(type), Is.TypeOf<MechImguiToolBar>());
            Assert.That(CustomViewFactory.CreateToolKitBar(type), Is.TypeOf<MechToolkitToolBar>());
        }

        /// <summary>真实动画倒拖、帧吸附及重开命中时刻的手部姿势应一致。</summary>
        [Test]
        public void HitRoundTripsToSamePoseOnIsolatedMech()
        {
            var scene = SceneManager.GetActiveScene();
            var roots = scene.rootCount;
            var dirty = scene.isDirty;
            var session = SequenceComposition.Create();
            using var composition = new EditorComposition(session);
            using var binding = composition.CreateBinding(this, () => { }, () => { }, new EditorViewRegistry(), SettingsSessionComposition.Create());
            var context = binding.Extensions;
            var sequence = new SequenceFactory().Create(typeof(MechActionSequence));
            sequence.AllTracks.First().Clips.Single().StartTime = .25f;
            sequence.Validate();
            session.Open(new SequenceOpenData(sequence));
            Assert.That(MechActionPreview.ActiveClip(context.Capture()), Is.Null);
            binding.Playback.Seek(.68f);
            var node = MechActionPreview.ActiveClip(context.Capture());
            var key = node.Field<string>(nameof(MechAnimationClip.AnimationKey));
            Assert.That(key, Is.EqualTo("DualSword.Attack01"));
            Animator copy;
            Quaternion rotation;
            using (var preview = new MechActionPreview(key))
            {
                Assert.That(preview.FrameRate, Is.EqualTo(30));
                Assert.That(preview.Duration, Is.EqualTo(node.Length).Within(.00001f));
                copy = preview.Animator;
                Assert.That(copy.fireEvents, Is.False);
                Assert.That(copy.gameObject.scene, Is.Not.EqualTo(scene));
                Assert.That(EditorUtility.IsPersistent(copy), Is.False);
                var hand = copy.GetBoneTransform(HumanBodyBones.RightHand);
                Assert.That(hand.Find("WeaponSocket_R").childCount, Is.GreaterThan(0));
                Assert.That(copy.GetBoneTransform(HumanBodyBones.LeftHand).Find("WeaponSocket_L").childCount, Is.GreaterThan(0));
                preview.Sample(node, .25f);
                var first = hand.rotation;
                var frame = preview.FrameAt(node, context.Capture().Time);
                Assert.That(frame, Is.EqualTo(13));
                var time = preview.TimeAt(node, frame);
                Assert.That(time, Is.EqualTo(.25f + 13f / 30f).Within(.000001f));
                Assert.That(context.AddPoint<MechEventTrack, HitMarker>(time), Is.Null);
                Assert.That(binding.Playback.Time, Is.EqualTo(time));
                Assert.That(session.IsDirty, Is.True);
                preview.Sample(node, binding.Playback.Time);
                rotation = hand.rotation;
                Assert.That(Quaternion.Angle(first, rotation), Is.GreaterThan(1f));
                context.Seek(preview.TimeAt(node, 30));
                preview.Sample(node, binding.Playback.Time);
                context.Seek(time);
                preview.Sample(node, binding.Playback.Time);
                Assert.That(Quaternion.Angle(rotation, hand.rotation), Is.LessThan(.1f));
            }
            Assert.That(copy == null, Is.True);
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, SequenceJsonCodec.CreateSaveSnapshot(session.Sequence));
                var json = File.ReadAllText(path);
                Assert.That(json, Does.Contain("DualSword.Attack01").And.Not.Contain("Assets/"));
                session.Open(new SequenceOpenData(SequenceJsonCodec.Decode(json)));
                var hit = context.Capture().Clips.Single(c => c.Type == typeof(HitMarker));
                Assert.That(hit.Length, Is.Zero);
                context.Seek(hit.Start);
                var state = context.Capture();
                var restored = MechActionPreview.ActiveClip(state);
                using var preview = new MechActionPreview(restored.Field<string>(nameof(MechAnimationClip.AnimationKey)));
                Assert.That(preview.FrameAt(restored, state.Time), Is.EqualTo(13));
                preview.Sample(restored, state.Time);
                Assert.That(Quaternion.Angle(rotation, preview.Animator.GetBoneTransform(HumanBodyBones.RightHand).rotation), Is.LessThan(.1f));
            }
            finally { File.Delete(path); }
            Assert.That(scene.rootCount, Is.EqualTo(roots));
            Assert.That(scene.isDirty, Is.EqualTo(dirty));
        }

        /// <summary>预览不能越过锁、停用状态或抢占正在进行的手势。</summary>
        [Test]
        public void MarkerCreationRespectsTrackAndTransactionState()
        {
            var session = SequenceComposition.Create();
            using var composition = new EditorComposition(session);
            using var binding = composition.CreateBinding(this, () => { }, () => { }, new EditorViewRegistry(), SettingsSessionComposition.Create());
            var context = binding.Extensions;
            session.Open(new SequenceOpenData(new MechActionSequence()));
            var events = session.Sequence.AllTracks.Last();
            events.IsLocked = true;
            Assert.That(context.AddPoint<MechEventTrack, HitMarker>(.5f), Is.Not.Null);
            events.IsLocked = false;
            events.IsActive = false;
            Assert.That(context.AddPoint<MechEventTrack, HitMarker>(.5f), Is.Not.Null);
            events.IsActive = true;
            session.BeginEdit();
            Assert.That(context.AddPoint<MechEventTrack, HitMarker>(.5f), Is.Not.Null);
            Assert.That(session.IsEditing, Is.True);
            session.EndEdit();
            Assert.That(events.Clips, Is.Empty);
            Assert.That(context.AddPoint<MechEventTrack, HitMarker>(.5f), Is.Null);
            Assert.That(context.AddPoint<MechEventTrack, HitMarker>(.5f), Is.Not.Null);
            Assert.That(events.Clips.Count, Is.EqualTo(1));
            session.Sequence.AllTracks.First().IsActive = false;
            Assert.That(MechActionPreview.ActiveClip(context.Capture()), Is.Null);
        }
    }
}
