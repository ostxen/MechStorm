using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TEngine.Extensions.UGUI.Feedback;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TEngine.Extensions.UGUI.Tests
{
    /// <summary>使用真实事件分发和隔离场景验证手势与反馈。</summary>
    public sealed class ButtonExTests
    {
        private Scene _scene;
        private GameObject _root, _go;
        private ButtonEx _button;
        private int _clicks, _doubles, _holds;
        private PointerEventData _input;
        private Action<AudioClip> _player;
        private Func<bool> _programmatic;
        private Func<UIAudioDevice> _device;
        private readonly List<Object> _resources = new();

        [SetUp]
        public void SetUp()
        {
            _player = UIAudioRouter.AudioPlayer;
            _programmatic = UIAudioRouter.ProgrammaticInputDetector;
            _device = UIAudioRouter.DeviceResolver;
            UIAudioRouter.AudioPlayer = null;
            UIAudioRouter.ProgrammaticInputDetector = null;
            UIAudioRouter.DeviceResolver = null;
            _scene = EditorSceneManager.NewPreviewScene();
            _root = Node("list");
            _go = Node("button");
            _go.transform.SetParent(_root.transform, false);
            _button = _go.AddComponent<ButtonEx>();
            _button.navigation = new Navigation { mode = Navigation.Mode.None };
            _clicks = _doubles = _holds = 0;
            _button.onClick.AddListener(() => _clicks++);
            _button.onDoubleClick.AddListener(() => _doubles++);
            _button.onPress.AddListener(() => _holds++);
            _input = Pointer(1);
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.ClosePreviewScene(_scene);
            foreach (var item in _resources) if (item) Object.DestroyImmediate(item);
            _resources.Clear();
            UIAudioRouter.DeviceResolver = _device;
            UIAudioRouter.ProgrammaticInputDetector = _programmatic;
            UIAudioRouter.AudioPlayer = _player;
        }

        private GameObject Node(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(go, _scene);
            return go;
        }

        private static PointerEventData Pointer(int id) => new(null) { pointerId = id, eligibleForClick = true };

        private void Down(PointerEventData p)
        {
            p.eligibleForClick = true;
            ExecuteEvents.Execute(_go, p, ExecuteEvents.pointerDownHandler);
        }

        private void Up(PointerEventData p)
        {
            ExecuteEvents.Execute(_go, p, ExecuteEvents.pointerUpHandler);
            if (p.eligibleForClick) ExecuteEvents.Execute(_go, p, ExecuteEvents.pointerClickHandler);
        }

        private void Click() { Down(_input); Up(_input); }

        private static void Call(object owner, string method, params object[] args) =>
            owner.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(owner, args);

        private void Tick(double seconds) => Call(_button, "Tick", Time.unscaledTimeAsDouble + seconds);

        [Test]
        public void NativeClickAndTwoShortHoldsAreSynchronous()
        {
            Click();
            Assert.AreEqual(1, _clicks);
            _button.canLongPress = true;
            Click(); Click();
            Assert.AreEqual(3, _clicks);
            _input.button = PointerEventData.InputButton.Right;
            Click();
            Assert.AreEqual(3, _clicks);
        }

        [Test]
        public void DisabledButtonAndCanvasGroupBlockBusinessButKeepHover()
        {
            int hover = 0;
            _button.onPointerEnter.AddListener(_ => hover++);
            _button.onPointerExit.AddListener(_ => hover++);
            _button.interactable = false;
            _button.OnPointerEnter(_input); Click(); _button.OnPointerExit(_input);
            _button.OnSubmit(new BaseEventData(null));
            Assert.AreEqual(2, hover);
            _button.interactable = true;
            var group = _root.AddComponent<CanvasGroup>();
            group.interactable = false;
            _button.SendMessage("OnCanvasGroupChanged");
            Assert.IsFalse(_button.IsInteractable());
            Click(); Tick(2);
            Assert.AreEqual(0, _clicks);
        }

        [Test]
        public void ExpiredSingleAndDoubleAreExclusive()
        {
            _button.canDoubleClick = true;
            _button.doubleClickInterval = 1;
            Click(); Tick(.2);
            Assert.AreEqual(0, _clicks);
            Tick(2);
            Assert.AreEqual(1, _clicks);
            Click(); Click(); Tick(2);
            Assert.AreEqual(1, _doubles);
            Assert.AreEqual(1, _clicks);
            _button.canClick = false;
            Click(); Click();
            Assert.AreEqual(2, _doubles);
        }

        [Test]
        public void ReenableDoesNotRevivePendingOrHeldInput()
        {
            _button.canDoubleClick = _button.canLongPress = true;
            Click(); Down(_input);
            _button.interactable = false;
            _button.interactable = true;
            Tick(2); Up(_input); Tick(3);
            Assert.AreEqual(0, _clicks + _doubles + _holds);
            Click(); _button.enabled = false; _button.enabled = true; Tick(2);
            Assert.AreEqual(0, _clicks);
        }

        [Test]
        public void HoldExitCancelsBeforeOrAfterThreshold()
        {
            _button.canLongPress = _button.responseOnceByPress = true;
            Down(_input); _button.OnPointerExit(_input); Tick(2); Up(_input);
            Assert.AreEqual(0, _holds);
            Down(_input); Tick(2); Tick(3); _button.OnPointerExit(_input); Tick(4); Up(_input);
            Assert.AreEqual(1, _holds);
            Assert.AreEqual(0, _clicks);
        }

        [Test]
        public void RepeatDoesNotCatchUpAfterAStall()
        {
            _button.canLongPress = true;
            _button.longPressInterval = .5f;
            Down(_input); Tick(.2); Assert.Zero(_holds);
            Tick(1.1); Tick(1.2); Assert.AreEqual(1, _holds);
            Tick(12); Assert.AreEqual(2, _holds);
            Up(_input); Tick(13); Assert.Zero(_clicks);
        }

        [Test]
        public void SecondPointerCannotStealPress()
        {
            int down = 0, up = 0;
            _button.onPointerDown.AddListener(_ => down++);
            _button.onPointerUp.AddListener(_ => up++);
            var second = Pointer(2);
            Down(_input); Down(second); Up(second);
            Assert.AreEqual(1, _button.PointerId);
            Up(_input);
            Assert.AreEqual((1, 1, 1), (down, up, _clicks));
            Assert.IsNull(_button.PointerId);
        }

        [Test]
        public void CooldownGuardsReentrantClicksSubmitAndDouble()
        {
            _button.clickCooldown = 10;
            _button.onClick.AddListener(() => { if (_clicks == 1) Click(); });
            Click(); _button.OnSubmit(new BaseEventData(null));
            _button.canDoubleClick = true;
            Click(); Click();
            Assert.AreEqual((1, 0), (_clicks, _doubles));
        }

        [Test]
        public void DisablingCooldownImmediatelyReleasesPriorDeadline()
        {
            _button.clickCooldown = 30f;
            Click(); Click();
            Assert.AreEqual(1, _clicks);
            _button.clickCooldown = 0f;
            Click();
            Assert.AreEqual(2, _clicks);
        }

        [Test]
        public void SubmitHonorsSingleSwitchAndBypassesDoubleWait()
        {
            _button.canClick = false;
            _button.OnSubmit(new BaseEventData(null));
            Assert.Zero(_clicks);
            _button.canClick = _button.canDoubleClick = true;
            _button.onClick.AddListener(() => _button.interactable = false);
            _button.OnSubmit(new BaseEventData(null));
            Assert.AreEqual(1, _clicks);
        }

        [Test]
        public void ListKeepsDragUnlessExplicitHandlerCancelsClickAndHold()
        {
            _root.AddComponent<ScrollRect>();
            Assert.AreSame(_root, ExecuteEvents.GetEventHandler<IDragHandler>(_go));
            var handler = _go.AddComponent<DragHandler>();
            Assert.AreSame(_go, ExecuteEvents.GetEventHandler<IDragHandler>(_go));
            int hits = 0;
            handler.onBeginDrag.AddListener(_ => hits++);
            handler.onDrag.AddListener(_ => hits++);
            handler.onEndDrag.AddListener(_ => hits++);
            _button.canLongPress = true;
            Down(_input);
            ExecuteEvents.Execute(_go, _input, ExecuteEvents.beginDragHandler);
            _input.dragging = true;
            ExecuteEvents.Execute(_go, _input, ExecuteEvents.dragHandler);
            Tick(3); Up(_input); ExecuteEvents.Execute(_go, _input, ExecuteEvents.endDragHandler);
            Assert.AreEqual(3, hits);
            Assert.IsFalse(handler.IsDragging);
            Assert.Zero(_clicks + _holds);
        }

        [Test]
        public void ScaleReturnsGraduallyAndReleasesIdleTarget()
        {
            var effect = _go.AddComponent<PressScaleFeedback>();
            effect.duration = 1;
            effect.pressedScale = Vector3.one * .5f;
            effect.OnPointerDown(_input); Call(effect, "Advance", 1f);
            Assert.AreEqual(.5f, _go.transform.localScale.x);
            effect.OnPointerUp(_input); Call(effect, "Advance", .5f);
            Assert.AreEqual(.75f, _go.transform.localScale.x);
            Call(effect, "Advance", .5f);
            Assert.AreEqual(Vector3.one, _go.transform.localScale);
            _go.transform.localScale = Vector3.one * 2;
            Call(effect, "Update");
            Assert.AreEqual(2f, _go.transform.localScale.x);
        }

        private UIAudioProfile Audio(string label)
        {
            var profile = ScriptableObject.CreateInstance<UIAudioProfile>();
            var clip = AudioClip.Create(label, 32, 1, 22050, false);
            _resources.Add(profile); _resources.Add(clip);
            profile.Rules = new[] { new UIAudioRule { cue = UIAudioCue.Click, devices = UIAudioDevice.All, clip = clip } };
            return profile;
        }

        [Test]
        public void DestroyedTopAndRepeatedDisposalRestorePriorProfile()
        {
            var plays = new List<string>();
            UIAudioRouter.AudioPlayer = clip => plays.Add(clip.name);
            using var first = UIAudioRouter.Bind(Audio("first"));
            var top = Audio("top");
            using var second = UIAudioRouter.Bind(top);
            Click(); Object.DestroyImmediate(top); Click(); second.Dispose(); Click();
            CollectionAssert.AreEqual(new[] { "top", "first", "first" }, plays);
        }

        [Test]
        public void OrderedMasksOverrideModesAndNoDuplicateSound()
        {
            var plays = new List<string>();
            UIAudioRouter.AudioPlayer = clip => plays.Add(clip.name);
            UIAudioRouter.DeviceResolver = () => UIAudioDevice.Touch;
            var global = Audio("global");
            var local = _go.AddComponent<UIAudioOverride>();
            var touch = Audio("local").Rules[0]; touch.devices = UIAudioDevice.Touch;
            global.Rules = new[] { global.Rules[0], touch };
            using var binding = UIAudioRouter.Bind(global);
            _go.AddComponent<ClickSoundFeedback>();
            Click(); local.Rules = new[] { touch }; Click();
            local.Mode = UIAudioOverrideMode.Silent; Click();
            local.Mode = UIAudioOverrideMode.Exclusive; local.Rules = null; Click();
            local.enabled = false; Click();
            UIAudioRouter.ProgrammaticInputDetector = () => true; Click();
            CollectionAssert.AreEqual(new[] { "global", "local", "global" }, plays);
        }

        [Test]
        public void ScaleReleasesOnDragExitAndFocusWithoutStealingButtonPointer()
        {
            var scale = _go.AddComponent<PressScaleFeedback>();
            scale.duration = 0;
            _go.AddComponent<DragHandler>();
            Down(_input);
            Assert.AreEqual(.95f, _go.transform.localScale.x);
            ExecuteEvents.Execute(_go, _input, ExecuteEvents.beginDragHandler);
            Assert.AreEqual(Vector3.one, _go.transform.localScale);
            Up(_input);
            ExecuteEvents.Execute(_go, _input, ExecuteEvents.endDragHandler);
            Down(_input);
            ExecuteEvents.Execute(_go, _input, ExecuteEvents.pointerExitHandler);
            Down(Pointer(2));
            Assert.AreEqual(Vector3.one, _go.transform.localScale);
            Assert.AreEqual(1, _button.PointerId);
            Up(_input);
            Down(_input);
            Assert.AreEqual(.95f, _go.transform.localScale.x);
            // EditMode 的 SendMessage 会断言非 ExecuteAlways 组件；分别调用两个失焦入口。
            typeof(Selectable).GetMethod("OnApplicationFocus", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_button, new object[] { false });
            Call(scale, "OnApplicationFocus", false);
            Assert.IsNull(_button.PointerId);
            Assert.AreEqual(Vector3.one, _go.transform.localScale);
            var next = Pointer(3);
            Down(next);
            Assert.AreEqual(3, _button.PointerId);
            Assert.AreEqual(.95f, _go.transform.localScale.x);
            Up(next);
        }

        [Test]
        public void ReverseOrderProtectsOwnerAndRestoresNonUniformChild()
        {
            var host = Node("host");
            var child = Node("icon");
            child.transform.SetParent(host.transform, false);
            var original = new Vector3(2, 3, 1);
            child.transform.localScale = original;
            var scale = host.AddComponent<PressScaleFeedback>();
            scale.target = child;
            scale.duration = 0;
            host.AddComponent<ButtonEx>().navigation = new Navigation { mode = Navigation.Mode.None };
            ExecuteEvents.Execute(host, _input, ExecuteEvents.pointerDownHandler);
            Assert.AreEqual(Vector3.Scale(original, scale.pressedScale), child.transform.localScale);
            ExecuteEvents.Execute(host, _input, ExecuteEvents.pointerExitHandler);
            ExecuteEvents.Execute(host, Pointer(2), ExecuteEvents.pointerDownHandler);
            Assert.AreEqual(original, child.transform.localScale);
            Assert.AreSame(host, ExecuteEvents.GetEventHandler<IPointerDownHandler>(child));
            Assert.AreSame(host, ExecuteEvents.GetEventHandler<IPointerClickHandler>(child));
        }

        [Test]
        public void NativeClickSoundFollowsClickSubmitAndWindowClose()
        {
            var go = Node("plain");
            var button = go.AddComponent<Button>();
            button.onClick.AddListener(() => button.interactable = false);
            var feedback = go.AddComponent<ClickSoundFeedback>();
            // 非 ExecuteAlways 组件在 EditMode 测试中显式进入运行时生命周期。
            Call(feedback, "OnEnable");
            using var binding = UIAudioRouter.Bind(Audio("click"));
            int n = 0;
            UIAudioRouter.AudioPlayer = _ => n++;
            ExecuteEvents.Execute(go, _input, ExecuteEvents.pointerClickHandler);
            Assert.AreEqual(1, n);
            button.OnSubmit(new BaseEventData(null));
            Assert.AreEqual(1, n);
            button.interactable = true;
            button.OnSubmit(new BaseEventData(null));
            Assert.AreEqual(2, n);
            Call(feedback, "OnDisable");
            button.onClick.Invoke();
            Assert.AreEqual(2, n);
            button.onClick.AddListener(() => { go.SetActive(false); Call(feedback, "OnDisable"); });
            Call(feedback, "OnEnable");
            button.interactable = true;
            button.OnPointerClick(_input);
            Assert.AreEqual(3, n);
            go.SetActive(true);
            go.AddComponent<UIAudioOverride>().Mode = UIAudioOverrideMode.Silent;
            Call(feedback, "OnEnable");
            button.interactable = true;
            button.OnPointerClick(_input);
            Assert.AreEqual(3, n);
        }

        [Test]
        public void PlainSurfaceAndExtendedButtonEmitOnlyOnce()
        {
            using var binding = UIAudioRouter.Bind(Audio("click"));
            int n = 0;
            UIAudioRouter.AudioPlayer = _ => n++;
            var fx = _go.AddComponent<ClickSoundFeedback>();
            Call(fx, "OnEnable");
            Click();
            Assert.AreEqual(1, n);
            _root.AddComponent<ClickSoundFeedback>();
            ExecuteEvents.Execute(_root, _input, ExecuteEvents.pointerClickHandler);
            _input.button = PointerEventData.InputButton.Right;
            ExecuteEvents.Execute(_root, _input, ExecuteEvents.pointerClickHandler);
            Assert.AreEqual(2, n);
        }

        [Test]
        public void MissingPlayerSkipsDetectionAndBindingHandlesAreIndependent()
        {
            var a = Audio("a");
            using var first = UIAudioRouter.Bind(a);
            using var second = UIAudioRouter.Bind(Audio("b"));
            using var third = UIAudioRouter.Bind(a);
            int checks = 0;
            UIAudioRouter.ProgrammaticInputDetector = () => { checks++; return false; };
            UIAudioRouter.DeviceResolver = () => { checks++; return UIAudioDevice.Touch; };
            Click();
            Assert.Zero(checks);
            var plays = new List<string>();
            UIAudioRouter.AudioPlayer = clip => plays.Add(clip.name);
            first.Dispose(); Click(); third.Dispose(); Click();
            CollectionAssert.AreEqual(new[] { "a", "b" }, plays);
        }

        [Test]
        public void BinderTracksInspectorChangesWithoutReorderingUnchangedProfiles()
        {
            var a = Audio("a");
            var b = Audio("b");
            var plays = new List<string>();
            UIAudioRouter.AudioPlayer = clip => plays.Add(clip.name);
            using var fallback = UIAudioRouter.Bind(Audio("base"));
            var binder = _root.AddComponent<UIAudioBinder>();
            try
            {
                binder.Profile = a;
                Call(binder, "OnEnable"); Click();
                using var top = UIAudioRouter.Bind(b);
                binder.Profile = a; Call(binder, "Update"); Click();
                top.Dispose();
                var serialized = new SerializedObject(binder);
                serialized.FindProperty("profile").objectReferenceValue = b;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Call(binder, "Update"); Click();
                Call(binder, "OnDisable"); Click();
                CollectionAssert.AreEqual(new[] { "a", "b", "b", "base" }, plays);
            }
            finally { Call(binder, "OnDisable"); }
        }

        [UnityTest]
        public IEnumerator AudioAndPlacementInspectorsDrawAndKeepRules()
        {
            var global = Audio("sample");
            var child = Node("bad placement");
            child.transform.SetParent(_go.transform, false);
            var press = child.AddComponent<PressScaleFeedback>();
            var sound = child.AddComponent<ClickSoundFeedback>();
            var local = _go.AddComponent<UIAudioOverride>();
            var sample = global.Rules[0];
            local.Rules = new[] { sample };
            local.Mode = UIAudioOverrideMode.Silent;
            global.Rules = new[] { sample, sample, new UIAudioRule { cue = UIAudioCue.Click, clip = sample.clip } };
            var other = Audio("other");
            var alternate = _root.AddComponent<UIAudioOverride>();
            alternate.Rules = new[] { other.Rules[0], sample };
            var selections = new Object[][]
            {
                new Object[] { global }, new Object[] { local }, new Object[] { press }, new Object[] { sound },
                new Object[] { global, other }, new Object[] { local, alternate }
            };
            var window = ScriptableObject.CreateInstance<ButtonInspectorWindow>();
            try
            {
                window.ShowUtility();
                foreach (var selection in selections)
                {
                    window.Drawn = false;
                    var item = selection[0];
                    window.Inspector = UnityEditor.Editor.CreateEditor(selection);
                    Assert.AreEqual(item.GetType().Name + "Editor", window.Inspector.GetType().Name);
                    var type = item == local ? window.Inspector.GetType().BaseType : window.Inspector.GetType();
                    var rules = (UnityEditorInternal.ReorderableList)type.GetField("_list", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(window.Inspector);
                    if (item == global && selection.Length == 1)
                    {
                        rules.onAddCallback(rules);
                        window.Inspector.serializedObject.ApplyModifiedPropertiesWithoutUndo();
                        Assert.AreEqual(4, global.Rules.Length);
                        Assert.AreEqual(UIAudioCue.Click, global.Rules[3].cue);
                        Assert.AreEqual(UIAudioDevice.All, global.Rules[3].devices);
                        Assert.IsNull(global.Rules[3].clip);
                        Assert.AreEqual(UIAudioDevice.None, global.Rules[2].devices);
                    }
                    window.Repaint();
                    for (int i = 0; i < 50 && !window.Drawn; i++) yield return null;
                    Assert.IsTrue(window.Drawn);
                    if (selection.Length > 1)
                    {
                        Assert.AreEqual(1, rules.count);
                        Assert.IsFalse(rules.displayAdd || rules.displayRemove || rules.draggable);
                    }
                    Object.DestroyImmediate(window.Inspector);
                }
                Assert.AreEqual(4, global.Rules.Length);
                Assert.AreEqual(1, other.Rules.Length);
                Assert.AreEqual(UIAudioOverrideMode.Silent, local.Mode);
                Assert.AreEqual(UIAudioOverrideMode.Fallback, alternate.Mode);
                Assert.AreEqual(1, local.Rules.Length);
                Assert.AreEqual(2, alternate.Rules.Length);
                Assert.AreSame(sample.clip, alternate.Rules[1].clip);
                Assert.AreSame(sample.clip, local.Rules[0].clip);
            }
            finally
            {
                if (window.Inspector) Object.DestroyImmediate(window.Inspector);
                window.Close();
            }
        }

        [UnityTest]
        public IEnumerator InspectorDrawsMixedAndExpandedFields()
        {
            var other = Node("second").AddComponent<ButtonEx>();
            other.canLongPress = other.canDoubleClick = true;
            var window = ScriptableObject.CreateInstance<ButtonInspectorWindow>();
            try
            {
                window.Inspector = UnityEditor.Editor.CreateEditor(new Object[] { _button, other });
                Assert.AreEqual("ButtonExEditor", window.Inspector.GetType().Name);
                window.Inspector.GetType().GetField("_showPointers", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(window.Inspector, true);
                window.ShowUtility(); window.Repaint();
                for (int i = 0; i < 40 && !window.Drawn; i++) yield return null;
                Assert.IsTrue(window.Drawn);
            }
            finally
            {
                Object.DestroyImmediate(window.Inspector);
                window.Close();
            }
        }
    }

    /// <summary>让多选 Inspector 在真实 IMGUI 布局和重绘中执行。</summary>
    internal sealed class ButtonInspectorWindow : EditorWindow
    {
        internal UnityEditor.Editor Inspector;
        internal bool Drawn;
        private void OnGUI()
        {
            if (!Inspector) return;
            Inspector.OnInspectorGUI();
            if (Event.current.type == EventType.Repaint) Drawn = true;
        }
    }
}
