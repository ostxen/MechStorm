using System.Linq;
using System.IO;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Composition;
using ActionSequenceEditor.Infrastructure;
using ActionSequenceEditor.Model;
using UnityEngine.UIElements;
using ActionSequenceEditor.Samples;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using ImguiWindow = ActionSequenceEditor.Views.IMGUI.ActionSequenceEditorWindow;
using ToolkitWindow = ActionSequenceEditor.Views.UIToolkit.ActionSequenceEditorWindow;

namespace MechStorm.ActionSequence.Tests
{
    /// <summary>验证目标工程内的窗口装配与点事件样例，不读写用户文档。</summary>
    public sealed class EditorIntegrationTests
    {
        [TestCase(typeof(BasicSequence), typeof(ActionSequenceEditor.Views.IMGUI.SequencePropertyInspector))]
        [TestCase(typeof(SampleGroup), typeof(ActionSequenceEditor.Views.IMGUI.GroupPropertyInspector))]
        [TestCase(typeof(EventTrack), typeof(ActionSequenceEditor.Views.IMGUI.TrackPropertyInspector))]
        [TestCase(typeof(EventMarker), typeof(ActionSequenceEditor.Views.IMGUI.ClipPropertyInspector))]
        public void StandardInspectorNeedsNoExtensionRegistration(System.Type target, System.Type expected)
        {
            Assert.That(ActionSequenceEditor.CustomViewFactory.CreateIMGUIInspector(target), Is.Null);
            Assert.That(ActionSequenceEditor.Views.IMGUI.PropertyInspector.CreateFor(target).GetType(), Is.EqualTo(expected));
        }

        [Test]
        public void ToolBarExtensionsAreOptionalAndSpecificToSample()
        {
            Assert.That(ActionSequenceEditor.CustomViewFactory.CreateIMGUIToolBar(typeof(BasicSequence)), Is.Null);
            Assert.That(ActionSequenceEditor.CustomViewFactory.CreateToolKitBar(typeof(BasicSequence)), Is.Null);
            Assert.That(ActionSequenceEditor.CustomViewFactory.CreateIMGUIToolBar(typeof(SampleSequence)), Is.TypeOf<SampleImguiToolBar>());
            Assert.That(ActionSequenceEditor.CustomViewFactory.CreateToolKitBar(typeof(SampleSequence)), Is.TypeOf<SampleToolkitUIToolBar>());
        }

        [System.Serializable]
        public sealed class EditorOnlySequence : ActionSequenceEditor.Model.ActionSequence { }

        [Test]
        public void DialogUsesCurrentDirectoryAndFactoryEligibility()
        {
            var path = "Assets/ActionSequenceEditor";
            var catalog = new SequenceDialogCatalog(() => path);
            Assert.That(catalog.DefaultSaveDirectory, Is.EqualTo(path));
            path = "Assets/../ProjectSettings";
            Assert.That(catalog.DefaultSaveDirectory, Is.EqualTo("Assets"));
            Assert.That(catalog.CreationTypes().All(SequenceFactory.CanCreate), Is.True);
            Assert.That(SequenceFactory.CanCreate(typeof(EditorOnlySequence)), Is.False);
            Assert.Throws<System.ArgumentException>(() => new SequenceFactory().Create(typeof(EditorOnlySequence)));
        }

        [Test]
        public void RenameCannotJoinOrCancelActiveGesture()
        {
            using var session = SequenceComposition.Create();
            var sequence = new SampleSequence();
            session.Open(new SequenceOpenData(sequence));
            var track = sequence.AllTracks.First();
            var original = track.Name;
            using var gesture = session.BeginEdit(new object());
            gesture.Update(() => track.Name = "drag");
            Assert.Throws<System.InvalidOperationException>(() => new NodeEditing(session).Rename(track, "other"));
            Assert.That(gesture.IsActive, Is.True);
            Assert.That(track.Name, Is.EqualTo("drag"));
            gesture.Cancel();
            Assert.That(session.Sequence.AllTracks.First().Name, Is.EqualTo(original));
            Assert.That(session.IsDirty, Is.False);
            new NodeEditing(session).Rename(session.Sequence.AllTracks.First(), "committed");
            Assert.That(session.IsDirty, Is.True);
        }

        [TestCase(0f, 2f)]
        [TestCase(3f, 3f)]
        [TestCase(5f, 2f)]
        [TestCase(6f, 2f)]
        public void RangePlayStartsInsideAndWraps(float start, float expected)
        {
            var sequence = new SampleSequence { RangeMin = 2, RangeMax = 5 };
            using var sampler = new SequenceSampler(() => sequence, _ => null);
            using var playback = new SequencePlayback(sampler) { RangePlaybackEnabled = true };
            sampler.CurrentTime = start;
            playback.Play(0);
            Assert.That(sampler.CurrentTime, Is.EqualTo(expected));
            playback.Update(5.25f - expected, 1);
            Assert.That(sampler.CurrentTime, Is.EqualTo(2.25f));
        }

        /// <summary>菜单绑定、时间轴控件、图标及样式须来自已导入的编辑器。</summary>
        [Test]
        public void WindowEntriesInitializeInHostProject()
        {
            var menus = TypeCache.GetMethodsWithAttribute<MenuItem>()
                .Where(m => m.DeclaringType == typeof(ImguiWindow) || m.DeclaringType == typeof(ToolkitWindow))
                .SelectMany(m => m.GetCustomAttributes(typeof(MenuItem), false).Cast<MenuItem>()).Select(m => m.menuItem);
            Assert.That(menus, Is.EquivalentTo(new[] { "ActionSequenceEditor/UI Toolkit", "ActionSequenceEditor/IMGUI" }));
            var imgui = ScriptableObject.CreateInstance<ImguiWindow>();
            try { Assert.That(imgui.Timeline, Is.Not.Null); }
            finally { Object.DestroyImmediate(imgui); }
            var toolkit = ScriptableObject.CreateInstance<ToolkitWindow>();
            try
            {
                toolkit.CreateGUI();
                Assert.That(toolkit.Canvas, Is.Not.Null);
                var welcome = toolkit.Canvas.Q("timeline-welcome");
                Assert.That(welcome.Children().OfType<Label>().Count(), Is.EqualTo(1));
                var buttons = welcome.Children().OfType<Button>().ToArray();
                Assert.That(buttons.Length, Is.EqualTo(3));
                Assert.That(buttons.All(b => b.style.fontSize.value.value == 16 && b.style.height.value.value == 44), Is.True);
                Assert.That(buttons.Select(b => b.style.marginTop.value.value), Is.EqualTo(new[] { 24f, 12f, 12f }));
                Assert.That(toolkit.Canvas.styleSheets.count, Is.GreaterThan(0));
                Assert.That(ActionSequenceEditor.Styles.PlayIcon, Is.Not.Null);
            }
            finally { Object.DestroyImmediate(toolkit); }
        }

        /// <summary>新建窗口默认选中基础样例，同时允许切换到综合样例。</summary>
        [Test]
        public void NewDialogOffersBothSamplesWithBasicSelected()
        {
            var catalog = new SequenceDialogCatalog();
            var types = catalog.CreationTypes();
            Assert.That(types.First(), Is.EqualTo(typeof(BasicSequence)));
            Assert.That(types, Does.Contain(typeof(SampleSequence)));
            var eligible = TypeCache.GetTypesDerivedFrom<ActionSequenceEditor.Model.ActionSequence>().Where(t => ProductTypeFilter.Includes(t) && !t.IsDefined(typeof(System.ObsoleteAttribute), true) && SequenceFactory.CanCreate(t));
            Assert.That(types, Is.EquivalentTo(eligible));
            var before = Resources.FindObjectsOfTypeAll<ActionSequenceEditor.Views.UIToolkit.SequenceCreationWindow>();
            ActionSequenceEditor.Views.UIToolkit.SequenceCreationWindow.ShowFor(catalog, (_, __) => false);
            var window = Resources.FindObjectsOfTypeAll<ActionSequenceEditor.Views.UIToolkit.SequenceCreationWindow>().Except(before).Single();
            try
            {
                window.CreateGUI();
                Assert.That(window.titleContent.text, Is.EqualTo(ActionSequenceEditor.EditorText.CreateSequence));
                Assert.That(window.rootVisualElement.Q<TextField>("document-name"), Is.Not.Null);
                var dropdown = window.rootVisualElement.Q<DropdownField>("document-type");
                Assert.That(dropdown.choices.Count, Is.EqualTo(types.Length));
                Assert.That(dropdown.index, Is.Zero);
                dropdown.index = System.Array.IndexOf(types, typeof(SampleSequence));
                Assert.That(dropdown.value, Does.StartWith(ActionSequenceEditor.EditorText.FeatureSample));
                Assert.That(window.rootVisualElement.Query<Button>().ToList().Count, Is.EqualTo(2));
            }
            finally { window.Close(); }
        }

        /// <summary>只对测试用的暂存文件制造写入或读回错误，其余操作走真实文件系统。</summary>
        private sealed class FaultyStagingFiles : IFileOperations
        {
            private readonly LocalFileOperations disk = new LocalFileOperations();
            private readonly bool failWrite;
            public FaultyStagingFiles(bool failWrite) { this.failWrite = failWrite; }
            public bool Exists(string path) => disk.Exists(path);
            public void Write(string path, byte[] bytes)
            {
                disk.Write(path, bytes);
                if (failWrite) throw new IOException("模拟暂存写入失败");
            }
            public byte[] Read(string path) => !failWrite && path.EndsWith(".tmp") ? new byte[] { 0 } : disk.Read(path);
            public void Replace(string staged, string target) => disk.Replace(staged, target);
            public void Move(string staged, string target) => disk.Move(staged, target);
            public void Delete(string path) => disk.Delete(path);
        }

        /// <summary>暂存文件部分写入或读回不一致时，不替换已有目标，也不遗留临时文件。</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void StagingFailurePreservesOriginal(bool failWrite)
        {
            var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "SequenceSave_" + System.Guid.NewGuid().ToString("N")));
            var target = Path.Combine(dir.FullName, "existing.json");
            var original = new byte[] { 1, 2 };
            try
            {
                File.WriteAllBytes(target, original);
                var writer = new AtomicFileWriter(new FaultyStagingFiles(failWrite));
                var error = Assert.Throws<IOException>(() => writer.Save(target, () => new byte[] { 3, 4 }, _ => { }, original));
                Assert.That(error.Message, Does.Contain(failWrite ? "模拟暂存写入失败" : "Staged document differs"));
                Assert.That(File.ReadAllBytes(target), Is.EqualTo(original));
                Assert.That(dir.GetFiles("*.tmp"), Is.Empty);
            }
            finally { dir.Delete(true); }
        }

        /// <summary>区分外部修改导致的写前拒绝和落盘后的导入失败，并核对文件及会话基线。</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void SaveReportsWhetherDocumentReachedDisk(bool externalChange)
        {
            var folder = "Assets/SequenceSaveTest_" + System.Guid.NewGuid().ToString("N");
            AssetDatabase.CreateFolder("Assets", Path.GetFileName(folder));
            var path = folder + "/Existing.json";
            var importCalls = 0;
            var repo = new SequenceFileRepository(import: _ => { importCalls++; throw new IOException("模拟导入失败"); });
            try
            {
                File.WriteAllText(path, SequenceJsonCodec.CreateSaveSnapshot(new BasicSequence()));
                using var session = SequenceComposition.Create(repo);
                session.Open(repo.Read(path));
                var structure = new StructureEditing(session, () => System.Array.Empty<ActionSequenceEditor.IDirectable>());
                structure.Create(session.Sequence, typeof(EventTrack));
                Assert.That(session.IsDirty, Is.True);
                var before = session.CommitVersion;
                var external = System.Text.Encoding.UTF8.GetBytes("外部修改");
                if (externalChange) File.WriteAllBytes(path, external);
                var result = SequenceComposition.Lifecycle(session, repo).Save();
                Assert.That(result.Succeeded, Is.False);
                Assert.That(result.Exception, Is.InstanceOf<IOException>());
                Assert.That(result.BytesCommitted, Is.EqualTo(!externalChange));
                Assert.That(session.IsDirty, Is.EqualTo(externalChange));
                Assert.That(session.CommitVersion, Is.EqualTo(externalChange ? before : before + 1));
                Assert.That(importCalls, Is.EqualTo(externalChange ? 0 : 1));
                if (externalChange) Assert.That(File.ReadAllBytes(path), Is.EqualTo(external));
                else
                {
                    Assert.That(result.Exception.InnerException?.Message, Is.EqualTo("模拟导入失败"));
                    Assert.That(repo.Read(path).Sequence.RootContainers.Single(), Is.TypeOf<EventTrack>());
                }
            }
            finally { AssetDatabase.DeleteAsset(folder); }
        }

        /// <summary>使用独立临时资源验证标签发现、旧文件补登记与错误文件隔离。</summary>
        [Test]
        public void DocumentIndexTracksOnlyValidatedSequences()
        {
            var folder = "Assets/SequenceIndexTest_" + System.Guid.NewGuid().ToString("N");
            var repo = new SequenceFileRepository();
            var catalog = new SequenceDialogCatalog();
            var session = SequenceComposition.Create(repo);
            using var composition = new EditorComposition(session, repo);
            var presenter = composition.CreateSequencePresenter();
            var lifecycle = SequenceComposition.Lifecycle(session, repo);
            AssetDatabase.CreateFolder("Assets", Path.GetFileName(folder));
            try
            {
                var created = folder + "/New.json"; var legacy = folder + "/Legacy.json";
                var invalid = folder + "/Other.json"; var copy = folder + "/Copy.json";
                Assert.That(lifecycle.Create(typeof(BasicSequence), created).Succeeded, Is.True);
                File.Copy(created, legacy); File.WriteAllText(invalid, "{\"grip\":1}");
                AssetDatabase.ImportAsset(legacy); AssetDatabase.ImportAsset(invalid);
                var old = repo.Load(legacy); var other = repo.Load(invalid);
                AssetDatabase.SetLabels(old, new[] { "Keep" });
                Assert.That(catalog.DocumentPaths().Where(p => p.StartsWith(folder)), Is.EquivalentTo(new[] { created }));
                Assert.That(presenter.OpenPicked(old), Is.True);
                Assert.That(AssetDatabase.GetLabels(old), Does.Contain("Keep"));
                Assert.That(catalog.DocumentPaths(), Does.Contain(legacy));
                Assert.That(lifecycle.SaveAs(copy).Succeeded, Is.True);
                Assert.That(catalog.DocumentPaths(), Does.Contain(copy));
                var current = session.Sequence;
                Assert.Throws<InvalidDataException>(() => presenter.OpenPicked(other));
                Assert.That(AssetDatabase.GetLabels(other), Does.Not.Contain("ActionSequence"));
                AssetDatabase.SetLabels(other, new[] { "ActionSequence" });
                Assert.Throws<InvalidDataException>(() => presenter.OpenPicked(other));
                Assert.That(session.Sequence, Is.SameAs(current)); Assert.That(session.Path, Is.EqualTo(copy));
            }
            finally { AssetDatabase.DeleteAsset(folder); }
        }

        /// <summary>实际弹窗中单击与搜索不打开文档，空结果没有 None 占位或预览。</summary>
        [Test]
        public void PickerSearchDoesNotOpenOnSelection()
        {
            var before = Resources.FindObjectsOfTypeAll<ActionSequenceEditor.Views.UIToolkit.SequencePickerWindow>();
            var calls = 0;
            ActionSequenceEditor.Views.UIToolkit.SequencePickerWindow.ShowFor(new SequenceDialogCatalog(), _ => { calls++; return false; });
            var window = Resources.FindObjectsOfTypeAll<ActionSequenceEditor.Views.UIToolkit.SequencePickerWindow>().Except(before).Single();
            try
            {
                window.CreateGUI(); var root = window.rootVisualElement;
                Assert.That(window.titleContent.text, Is.EqualTo(ActionSequenceEditor.EditorText.OpenSequence));
                Assert.That(root.Q("document-preview"), Is.Null);
                var list = root.Q<ListView>("document-list");
                if (list.itemsSource.Count > 0) list.selectedIndex = 0;
                root.Q<UnityEditor.UIElements.ToolbarSearchField>("document-search").value = System.Guid.NewGuid().ToString();
                Assert.That(list.itemsSource.Count, Is.Zero);
                Assert.That(root.Q<Button>("dialog-submit").enabledSelf, Is.False);
                Assert.That(root.Q<Button>("document-browse"), Is.Not.Null);
                Assert.That(calls, Is.Zero);
            }
            finally { window.Close(); }
        }

        /// <summary>使用编辑事务从空文档创建根轨和点，保存到临时文件后读回。</summary>
        [Test]
        public void BlankSequenceRoundTripsRootEventWithoutGroup()
        {
            using var session = SequenceComposition.Create();
            Assert.That(typeof(BasicSequence).FullName, Is.EqualTo("ActionSequenceEditor.Model.BasicSequence"));
            var sequence = new BasicSequence();
            session.Open(new SequenceOpenData(sequence));
            Assert.That(sequence.RootContainers, Is.Empty);
            var editing = new StructureEditing(session, () => System.Array.Empty<ActionSequenceEditor.IDirectable>());
            var track = (EventTrack)editing.Create(sequence, typeof(EventTrack));
            Assert.That(track.Clips, Is.Empty);
            editing.Create(track, typeof(EventMarker), .75f);
            var file = Path.GetTempFileName();
            try
            {
                var json = SequenceJsonCodec.CreateSaveSnapshot(sequence);
                Assert.That(json, Does.Contain("\"rootContainers\""));
                Assert.Throws<InvalidDataException>(() => SequenceJsonCodec.Decode(json.Replace("\"rootContainers\"", "\"rootItems\"")));
                File.WriteAllText(file, json);
                var restored = SequenceJsonCodec.Decode(File.ReadAllText(file));
                var marker = ((EventTrack)restored.RootContainers.Single()).Clips.Single();
                Assert.That(marker, Is.TypeOf<EventMarker>());
                Assert.That(marker.StartTime, Is.EqualTo(.75f));
                Assert.That(marker.Length, Is.Zero);
            }
            finally { File.Delete(file); }
        }

        /// <summary>综合样例可读回点轨；已废弃的类型标识不应被接受。</summary>
        [Test]
        public void SampleContainsEditablePointTrack()
        {
            var json = SequenceJsonCodec.Encode(new SampleSequence());
            var oldJson = json.Replace(typeof(SampleSequence).FullName, "ActionSequenceEditor.Samples.FeatureSample.FeatureSampleSequence");
            Assert.That(oldJson, Is.Not.EqualTo(json));
            Assert.Throws<InvalidDataException>(() => SequenceJsonCodec.Decode(oldJson));
            var oldNamespace = json.Replace("ActionSequenceEditor.Samples.", "ActionSequenceEditor.Samples.FeatureSample.");
            Assert.That(typeof(SampleSequence).FullName, Is.EqualTo("ActionSequenceEditor.Samples.SampleSequence"));
            Assert.Throws<InvalidDataException>(() => SequenceJsonCodec.Decode(oldNamespace));
            var sequence = (SampleSequence)SequenceJsonCodec.Decode(json);
            var markers = sequence.RootContainers.OfType<SampleGroup>().First().Tracks.OfType<SampleMarkerTrack>().Single().Clips;
            Assert.That(markers.Select(m => m.StartTime), Is.EqualTo(new[] { .5f, 2.5f, 6f }));
            Assert.That(markers.All(m => m is FeatureSampleMarker && m.Length == 0), Is.True);
        }
    }
}
