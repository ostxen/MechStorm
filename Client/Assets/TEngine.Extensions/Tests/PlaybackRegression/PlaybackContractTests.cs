using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;
using UnityEngine;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace TEngine.Extensions.PlayableAnimation.Tests
{
    public sealed class PlaybackContractTests
    {
        private GameObject _owner;
        private AnimationClip _clip;
        private AnimationClipLibrary _library;
        private PlayableAnimationController _controller;

        [Test]
        public void AnimationIdsUseOrdinalEqualityAndExplicitStringPlayback()
        {
            var id = new AnimationId(new string("Base".ToCharArray()));
            Assert.IsTrue(_controller.HasClip(id));
            Assert.IsFalse(_controller.HasClip(new AnimationId("base")));
            Assert.IsFalse(default(AnimationId).IsValid);
            Assert.IsTrue(_controller.Play(id, 0f));
            Assert.AreEqual(id, _controller.Layers[0].CurrentId);
            Assert.AreEqual(id, _controller.GetState(id).Id);
            Assert.IsFalse(typeof(AnimationId).GetMethods().Any(m => m.Name == "op_Implicit"));
            var state = _controller.GetState(id);
            Assert.True(_controller.Play("Base", 0f));
            Assert.AreSame(state, _controller.Layers[0].CurrentState);
            Assert.False(_controller.Play("base"));
            Assert.AreNotSame(state, _controller.GetState(new AnimationId("Upper")));
        }

        [Test]
        public void H2_DirectStatesWithoutLibraryOwnNoLeases()
        {
            _controller.ResetController();
            _controller.Initialize();
            var layer = _controller.Layers[0];
            var second = Object.Instantiate(_clip);
            second.name = _clip.name = "Base";
            try
            {
                Assert.True(_controller.Play(_clip));
                var first = layer.CurrentState;
                Assert.Null(layer.CurrentId);
                Assert.False(first.Id.IsValid);
                Assert.False(_controller.Play("Base"));
                layer.Play(second);
                Assert.AreSame(second, layer.CurrentState.Clip);
                Assert.AreNotSame(first, layer.CurrentState);
                layer.Play(_clip, 0f);
                Assert.AreSame(first, layer.CurrentState);
                var slow = new AnimationClipConfig(_clip, new AnimationPlaybackDefaults { Speed = .5f, WrapMode = WrapMode.Once });
                _controller.Play(slow);
                var a = layer.CurrentState;
                Assert.AreNotSame(first, a);
                layer.Play(TransitionTarget("Base"), 0f);
                Assert.AreEqual(2f, layer.CurrentState.Speed);
                Assert.AreEqual(.5f, a.Speed);
                layer.Play(slow);
                Assert.AreSame(a, layer.CurrentState);
                var snapshot = _controller.CaptureSnapshot();
                Assert.Zero(snapshot.LeaseCount);
                Assert.AreEqual(4, snapshot.StateCount);
                Assert.True(snapshot.States.All(s => !s.Id.IsValid && s.DisplayName == "Base"));
                _controller.BindLibrary(_library);
                Assert.False(first.IsValid);
                Assert.Throws<ObjectDisposedException>(() => layer.Play(a));
                _controller.Play(_clip);
                Assert.AreNotSame(first, layer.CurrentState);
                Assert.AreNotSame(_controller.GetState(new AnimationId("Base")), layer.CurrentState);
            }
            finally { Object.DestroyImmediate(second); }
        }

        [Test]
        public void H4_HandleRejectsOtherControllerOrLayerAndReusesSourceRules()
        {
            var transition = TransitionTarget("Base");
            var layer = _controller.Layers[0];
            Assert.True(layer.Play("Base", 0f));
            layer.Play(transition);
            var handle = layer.CurrentState;
            Assert.AreEqual(.4f, handle.RemainingFadeDuration, .001f);
            _controller.Play("Base", 0f);
            _controller.Play(handle, 0f);
            Assert.AreSame(handle, layer.CurrentState);
            Assert.Zero(handle.RemainingFadeDuration);
            var upper = _controller.Layers[1];
            upper.Play(transition);
            Assert.AreNotSame(handle, upper.CurrentState);
            Assert.Throws<ArgumentException>(() => upper.Play(handle));
            Assert.Throws<ArgumentException>(() => _controller.Play(upper.CurrentState));
            var other = new GameObject("Other", typeof(Animator), typeof(PlayableAnimationController));
            try
            {
                var controller = other.GetComponent<PlayableAnimationController>();
                Assert.Throws<ArgumentException>(() => controller.Play(handle));
                controller.ResetController();
            }
            finally { Object.DestroyImmediate(other); }
        }

        [Test]
        public void H5_AnonymousOnceCanReplayWithoutOldListeners()
        {
            _controller.Play(_clip, 0f);
            var state = _controller.Layers[0].CurrentState;
            state.AddMarker(new AnimationEventMarker("Hit", .2f));
            int count = 0;
            state.MarkerReached += record => { Assert.AreSame(state, record.State); Assert.False(record.Id.IsValid); count++; };
            state.Completed += _ => count++;
            _controller.Evaluate(0f);
            _controller.Evaluate(1.1f);
            Assert.AreEqual(2, count);
            Assert.True(state.IsComplete);
            _controller.Play(state);
            Assert.False(state.IsComplete);
            _controller.Evaluate(0f);
            _controller.Evaluate(1.1f);
            Assert.AreEqual(2, count);
        }

        [Test]
        public void H6_InvalidDirectRequestsDoNotCreateNodes()
        {
            Assert.Throws<ArgumentException>(() => _controller.Play(new AnimationClipConfig()));
            Assert.Throws<ArgumentException>(() => _controller.Play(new AnimationClipConfig(_clip, default)));
            Assert.Throws<InvalidOperationException>(() => _controller.Play(_clip, float.NaN));
            Assert.Zero(_controller.CaptureSnapshot().StateCount);
        }

        [Test]
        public void H8_InlineTransitionUsesInspectorDataAndIsolatedPreview()
        {
            using var serialized = new SerializedObject(_library);
            var property = serialized.FindProperty("_entries.Array.data[0]");
            var transition = (AnimationClipConfig)property.boxedValue;
            Assert.Null(transition.ValidationError());
            Assert.AreSame(_clip, transition.Clip);
            property.isExpanded = true;
            Assert.Greater(EditorGUI.GetPropertyHeight(property, true), EditorGUIUtility.singleLineHeight * 2);
            var type = Type.GetType("TEngine.Extensions.Editor.Animation.ClipPreviewWindow, TEngine.Extensions.Editor", true);
            var window = (EditorWindow)ScriptableObject.CreateInstance(type);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            try
            {
                window.Show();
                type.GetMethod("SetModel", flags).Invoke(window, new object[] { _owner });
                type.GetMethod("SetTransition", flags).Invoke(window, new object[] { transition });
                var session = type.GetField("_session", flags).GetValue(window);
                Assert.AreSame(_clip, session.GetType().GetProperty("Clip").GetValue(session));
                Assert.Zero(_controller.CaptureSnapshot().StateCount);
            }
            finally { window.Close(); }
        }

        [Test]
        public void RegisteredTransitionSharesStateOnlyWithTheExactInstance()
        {
            var id = new AnimationId("Base");
            Assert.True(_library.TryGet(id, out var registered));
            var layer = _controller.Layers[0];
            _controller.Play(registered, 0f);
            var original = layer.CurrentState;
            Assert.AreEqual(id, layer.CurrentId);
            _controller.Play("Base");
            Assert.AreSame(original, layer.CurrentState);
            layer.Play(id);
            Assert.AreSame(original, layer.CurrentState);
            Assert.AreEqual(1, _controller.CaptureSnapshot().StateCount);
            var separate = Entry("Base", WrapMode.Loop);
            _controller.Play(separate);
            var local = layer.CurrentState;
            Assert.AreNotSame(original, local);
            Assert.Null(layer.CurrentId);
            Assert.AreSame(original, _controller.GetState(id));
            layer.Play(separate);
            Assert.AreSame(local, layer.CurrentState);
            Assert.Throws<InvalidOperationException>(() => _controller.AddClip(separate));
            var upper = _controller.Layers[1];
            upper.Play(registered);
            Assert.AreSame(upper.GetState(id), upper.CurrentState);
            Assert.AreNotSame(original, upper.CurrentState);
            _controller.BindLibrary(_library);
            Assert.False(original.IsValid);
            Assert.False(local.IsValid);
            _controller.Play(registered);
            Assert.AreSame(_controller.GetState(id), layer.CurrentState);
        }

        [Test]
        public void IndependentTransitionDoesNotNeedIdButRegistrationDoes()
        {
            var anonymous = new AnimationClipConfig(_clip);
            Assert.True(_controller.Play(anonymous));
            Assert.Null(_controller.Layers[0].CurrentId);
            Assert.Throws<InvalidOperationException>(() => _controller.AddClip(anonymous));
            var other = Entry("Other", WrapMode.Once);
            _controller.AddClip(other);
            _controller.Play(other);
            Assert.AreSame(_controller.GetState(other.Id), _controller.Layers[0].CurrentState);
            ((List<AnimationClipConfig>)_library.Entries).Add(anonymous);
            Assert.Throws<InvalidOperationException>(() => _controller.BindLibrary(_library));
            Assert.True(_controller.HasClip(other.Id));
        }

        [SetUp]
        public void SetUp()
        {
            _owner = new GameObject("PlaybackContractTests");
            _owner.SetActive(false);
            _owner.AddComponent<Animator>();
            _controller = _owner.AddComponent<PlayableAnimationController>();
            _controller.Initialize();
            _clip = new AnimationClip();
            _clip.SetCurve("", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0f, 0f, 1f, 1f));
            _library = ScriptableObject.CreateInstance<AnimationClipLibrary>();
            AddEntry("Base");
            AddEntry("Upper");
            _controller.BindLibrary(_library);
        }

        [TearDown]
        public void TearDown()
        {
            _controller.ResetController();
            Object.DestroyImmediate(_owner);
            Object.DestroyImmediate(_library);
            Object.DestroyImmediate(_clip);
        }

        [Test]
        public void Layers_DefaultMutedAndPlayIndependently()
        {
            Assert.That(_controller.Layers[0].Weight, Is.EqualTo(1f));
            Assert.That(_controller.Layers[1].Weight, Is.Zero);
            _controller.Layers[1].Weight = .5f;
            _controller.Play(new AnimationId("Base"), 0f);
            _controller.Layers[1].Play(new AnimationId("Upper"), 0f);
            var lower = _controller.Layers[0].CurrentState;
            var upper = _controller.Layers[1].CurrentState;
            Assert.That(lower.Id.Value, Is.EqualTo("Base"));
            Assert.That(upper.Id.Value, Is.EqualTo("Upper"));
            _controller.Layers[1].Stop();
            Assert.That(lower.IsPlaying, Is.True);
            Assert.That(upper.PlaybackState, Is.EqualTo(AnimationPlaybackState.Stopped));
        }

        [Test]
        public void PauseResumePreservesTimeAndStopResetsAllLayers()
        {
            _controller.Play(new AnimationId("Base"), 0f);
            _controller.Layers[1].Play(new AnimationId("Upper"), 0f);
            var state = _controller.Layers[1].GetState(new AnimationId("Upper"));
            state.Time = 0.4f;
            _controller.Pause();
            Assert.That(state.IsPlaying, Is.False);
            _controller.Resume();
            Assert.That(state.Time, Is.EqualTo(0.4f).Within(0.001f));
            _controller.Stop();
            foreach (var bound in new[] { _controller.GetState(new AnimationId("Base")), state })
            {
                Assert.That(bound.Time, Is.Zero);
                Assert.That(bound.PlaybackState, Is.EqualTo(AnimationPlaybackState.Stopped));
                Assert.That(bound.Weight, Is.Zero);
            }
        }

        [Test]
        public void CompletedIsQueuedOnceAndReplayCanCompleteAgain()
        {
            var count = 0;
            _controller.EventQueue.Completed += _ => count++;
            var state = _controller.GetState(new AnimationId("Base"));
            _controller.Play(new AnimationId("Base"), 0f);
            CompleteCurrentNode(state);
            Assert.That(count, Is.Zero);
            _controller.EventQueue.Flush();
            _controller.EventQueue.Flush();
            Assert.That(count, Is.EqualTo(1));
            Assert.That(state.IsPlaying, Is.False);
            _controller.Play(new AnimationPlaybackOptions(new AnimationId("Base"))
            {
                WrapMode = WrapMode.Once,
                FadeDuration = 0f
            });
            CompleteCurrentNode(state);
            _controller.EventQueue.Flush();
            Assert.That(count, Is.EqualTo(2));
        }

        [Test]
        public void StopDiscardsPendingCompletion()
        {
            var count = 0;
            _controller.EventQueue.Completed += _ => count++;
            _controller.Play(new AnimationId("Base"), 0f);
            CompleteCurrentNode(_controller.GetState(new AnimationId("Base")));
            _controller.Stop();
            _controller.EventQueue.Flush();
            Assert.That(count, Is.Zero);
        }

        [Test]
        public void RebindInvalidatesHandleAndDoesNotRetainChildren()
        {
            var oldState = _controller.GetState(new AnimationId("Base"));
            for (var i = 0; i < 4; i++) _controller.BindLibrary(_library);
            Assert.That(oldState.IsValid, Is.False);
            Assert.Throws<ObjectDisposedException>(() => { var unused = oldState.Time; });
            var children = (List<AnimationPlayableNode>)typeof(AnimationPlayableNode)
                .GetProperty("Children", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(_controller.Layers[0].Mixer);
            Assert.Zero(children.Count);
            _controller.GetState(new AnimationId("Base"));
            Assert.That(children.Count, Is.EqualTo(1));
        }

        [Test]
        public void CancellationAfterProviderReturnsReleasesUntrackedLease()
        {
            var catalog = ScriptableObject.CreateInstance<AnimationClipCatalog>();
            try
            {
                var entry = new AnimationClipCatalogEntry();
                SetField(entry, "_animationId", "Late");
                SetField(entry, "_defaults", _library.Entries[0].Defaults);
                ((List<AnimationClipCatalogEntry>)catalog.Entries).Add(entry);
                var released = 0;
                var lease = new AnimationClipLease(new AnimationId("Late"), _clip, () => released++);
                var provider = new ResettingProvider(_controller, lease);
                var task = _controller.BindCatalogAsync(catalog, provider);
                Assert.Throws<OperationCanceledException>(() => task.GetAwaiter().GetResult());
                Assert.That(released, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void CartesianWeights_ExactMatchClearsEarlierWeights()
        {
            var weights = new float[3];
            new CartesianBlendWeightCalculator2D().Calculate(Vector2.right,
                new[] { Vector2.zero, Vector2.right, Vector2.up }, weights);
            Assert.That(weights, Is.EqualTo(new[] { 0f, 1f, 0f }));
        }

        [Test]
        public void BlendTree_RejectsExcessChildrenAndNonFiniteParameters()
        {
            var graph = PlayableGraph.Create();
            var mixer = new AnimationBlendTree2D(graph, new[] { Vector2.zero });
            var first = new AnimationClipNode(graph, _clip);
            var extra = new AnimationClipNode(graph, _clip);
            try
            {
                mixer.AddChild(first);
                Assert.Throws<InvalidOperationException>(() => mixer.AddChild(extra));
                Assert.Throws<ArgumentOutOfRangeException>(() => mixer.Parameter = new Vector2(float.NaN, 0f));
            }
            finally
            {
                mixer.Dispose();
                extra.Dispose();
                graph.Destroy();
            }
        }

        [Test]
        public void Sequence_AutoAdvancesOnNextUpdate()
        {
            var graph = PlayableGraph.Create();
            var sequence = new AnimationSequenceNode(graph) { AutoAdvanceOnComplete = true };
            var first = new AnimationClipNode(graph, _clip, WrapMode.Once);
            var second = new AnimationClipNode(graph, _clip, WrapMode.Once);
            try
            {
                sequence.AddEntry(first);
                sequence.AddEntry(second);
                sequence.Play();
                first.Time = first.Length;
                sequence.PostUpdate(0f);
                Assert.That(sequence.CurrentIndex, Is.Zero);
                sequence.Update(0f);
                Assert.That(sequence.CurrentIndex, Is.EqualTo(1));
                second.Time = second.Length;
                sequence.PostUpdate(0f);
                sequence.Update(0f);
                Assert.That(sequence.PlaybackState, Is.EqualTo(AnimationPlaybackState.Completed));
            }
            finally
            {
                sequence.Dispose();
                graph.Destroy();
            }
        }

        [Test]
        public void PauseAtFadeStartResumesZeroWeightTarget()
        {
            _controller.Layers[1].Play(new AnimationId("Upper"), 1f);
            var state = _controller.Layers[1].GetState(new AnimationId("Upper"));
            Assert.That(state.Weight, Is.Zero);
            _controller.Pause();
            _controller.Layers[1].Mixer.Update(0.5f);
            Assert.That(state.Weight, Is.Zero);
            _controller.Resume();
            Assert.That(state.IsPlaying, Is.True);
            _controller.Layers[1].Mixer.Update(0.5f);
            Assert.That(state.Weight, Is.EqualTo(0.5f).Within(0.001f));
        }

        [Test]
        public void MarkersCanBeRegisteredThroughStateHandle()
        {
            var state = _controller.GetState(new AnimationId("Base"));
            state.AddMarker(new AnimationEventMarker("Hit", 0.3f));
            var count = 0;
            _controller.EventQueue.EventReceived += record =>
            {
                Assert.That(record.Marker.Id, Is.EqualTo("Hit"));
                count++;
            };
            _controller.Play(new AnimationId("Base"), 0f);
            var node = _controller.Layers[0].Mixer.CurrentNode;
            node.Output.SetTime(0.5d);
            node.PostUpdate(0.5f);
            _controller.EventQueue.Flush();
            Assert.That(count, Is.EqualTo(1));
            state.ClearMarkers();
        }

        [Test]
        public void ReplayBeforeFlushDiscardsOldCompletion()
        {
            var count = 0;
            _controller.EventQueue.Completed += _ => count++;
            _controller.Play(new AnimationId("Base"), 0f);
            CompleteCurrentNode(_controller.GetState(new AnimationId("Base")));
            _controller.Play(new AnimationId("Base"), 0f);
            _controller.EventQueue.Flush();
            Assert.That(count, Is.Zero);
        }

        [Test]
        public void ClearSubscribersRemovesCompletionCallbacks()
        {
            var count = 0;
            _controller.EventQueue.Completed += _ => count++;
            _controller.EventQueue.ClearSubscribers();
            _controller.Play(new AnimationId("Base"), 0f);
            CompleteCurrentNode(_controller.GetState(new AnimationId("Base")));
            _controller.EventQueue.Flush();
            Assert.That(count, Is.Zero);
        }

        [Test]
        public void JobFirstInputUsesPortZero()
        {
            var graph = PlayableGraph.Create();
            var job = new TransformOffsetAnimationJobNode(graph, _owner.GetComponent<Animator>(),
                Array.Empty<Transform>(), Array.Empty<Vector3>());
            try
            {
                var clip = new AnimationClipNode(graph, _clip);
                Assert.That(job.AddInput(clip), Is.Zero);
                Assert.That(job.Output.GetInputCount(), Is.EqualTo(1));
            }
            finally
            {
                job.Dispose();
                graph.Destroy();
            }
        }

        [Test]
        public void UnsupportedWrapModeIsRejected()
        {
            var options = new AnimationPlaybackOptions(new AnimationId("Base")) { WrapMode = WrapMode.PingPong };
            Assert.That(options.IsValid, Is.False);
            Assert.Throws<InvalidOperationException>(() => _controller.Play(options));
        }

        [Test]
        public void BlendTree1D_RegistersPairedSamplesAndUsesIndependentClipNodes()
        {
            var leaseCount = _controller.CaptureSnapshot().LeaseCount;
            var handle = _controller.RegisterBlendTree(new AnimationId("Move"), MovementDefinition());
            var root = (AnimationBlendTree1D)handle.Root;
            Assert.Zero(_controller.Layers[0].States.Count);
            _controller.GetState(new AnimationId("Base"));
            Assert.That(_controller.Layers[0].Mixer.ChildNodes.Count, Is.EqualTo(2));
            Assert.That(_controller.CaptureSnapshot().LeaseCount, Is.EqualTo(leaseCount));
            Assert.That(root.ChildNodes[0], Is.Not.SameAs(_controller.Layers[0].Mixer.ChildNodes[1]));
            Assert.That(((AnimationClipNode)root.ChildNodes[0]).WrapMode, Is.EqualTo(WrapMode.Loop));
            _controller.SetBlendTreeParameter(new AnimationId("Move"), 0.25f);
            Assert.That(root.GetChildWeight(0), Is.EqualTo(0.75f).Within(0.0001f));
            Assert.That(root.GetChildWeight(1), Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(_controller.Play(new AnimationId("Move"), 0f), Is.True);
            var current = _controller.Layers[0].CurrentBlendTree;
            Assert.That(current, Is.SameAs(handle));
            Assert.IsNull(_controller.Layers[0].CurrentState);
            var key = _controller.Layers[0].CurrentId;
            Assert.That(key, Is.EqualTo(new AnimationId("Move")));
            Assert.That(_controller.CaptureSnapshot().BlendTreeCount, Is.EqualTo(1));
            Assert.That(_controller.BuildMonitorLabelTable()[root.Output.GetHandle()], Does.Contain("Move"));
        }

        [Test]
        public void BlendTree2D_UsesCartesianOrDirectionalCalculator()
        {
            var samples = new[]
            {
                new AnimationBlendTreeSample2D(new AnimationId("Base"), Vector2.right),
                new AnimationBlendTreeSample2D(new AnimationId("Upper"), Vector2.up)
            };
            var cartesian = _controller.RegisterBlendTree(new AnimationId("Cartesian"),
                new AnimationBlendTree2DDefinition(samples));
            _controller.SetBlendTreeParameter(new AnimationId("Cartesian"), Vector2.up);
            Assert.That(cartesian.Root.GetChildWeight(0), Is.Zero);
            Assert.That(cartesian.Root.GetChildWeight(1), Is.EqualTo(1f));

            var directional = _controller.RegisterBlendTree(new AnimationId("Direction"),
                new AnimationBlendTree2DDefinition(samples, calculator: new DirectionalBlendWeightCalculator2D()));
            directional.SetParameter(Vector2.one);
            Assert.That(directional.Root.GetChildWeight(0), Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(directional.Root.GetChildWeight(1), Is.EqualTo(0.5f).Within(0.0001f));
            directional.SetParameter(Vector2.zero);
            Assert.That(directional.Root.GetChildWeight(0), Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(directional.Root.GetChildWeight(1), Is.EqualTo(0.5f).Within(0.0001f));
            var idle = _controller.RegisterBlendTree(new AnimationId("IdleMove"), new AnimationBlendTree2DDefinition(new[]
            {
                new AnimationBlendTreeSample2D(new AnimationId("Base"), Vector2.zero),
                new AnimationBlendTreeSample2D(new AnimationId("Upper"), Vector2.up)
            }, calculator: new DirectionalBlendWeightCalculator2D()));
            idle.SetParameter(Vector2.up * 0.25f);
            Assert.That(idle.Root.GetChildWeight(0), Is.EqualTo(0.75f).Within(0.0001f));
            Assert.That(idle.Root.GetChildWeight(1), Is.EqualTo(0.25f).Within(0.0001f));
        }

        [Test]
        public void BlendTree_NestedDefinitionsCreateSeparateOwnedNodes()
        {
            var childDefinition = MovementDefinition();
            var definition = new AnimationBlendTree2DDefinition(new[]
            {
                new AnimationBlendTreeSample2D(childDefinition, Vector2.zero),
                new AnimationBlendTreeSample2D(childDefinition, Vector2.right)
            });
            var handle = _controller.RegisterBlendTree(new AnimationId("Nested"), definition);
            var root = handle.Root;
            var first = (AnimationBlendTree1D)root.ChildNodes[0];
            var second = (AnimationBlendTree1D)root.ChildNodes[1];
            Assert.That(first, Is.Not.SameAs(second));
            Assert.That(first.ChildNodes[0], Is.Not.SameAs(second.ChildNodes[0]));
            first.Parameter = 0.4f;
            Assert.That(second.Parameter, Is.Zero);
            _controller.Play(new AnimationId("Nested"), 0f);
            Assert.That(first.IsActive, Is.True);
            Assert.That(second.IsActive, Is.False);
            handle.SetParameter(Vector2.right);
            Assert.That(first.IsActive, Is.False);
            Assert.That(second.IsActive, Is.True);
            _controller.BindLibrary(_library);
            Assert.That(handle.IsValid, Is.False);
            Assert.That(root.IsDisposed && first.IsDisposed && second.IsDisposed, Is.True);
            Assert.That(first.ChildNodes[0].IsDisposed, Is.True);
            Assert.Throws<ObjectDisposedException>(() => handle.SetParameter(Vector2.zero));
            Assert.That(_controller.BlendTrees.Count, Is.Zero);
        }

        [Test]
        public void BlendTree_PauseAtFadeStartAndStopReplayPreserveParameter()
        {
            var handle = _controller.RegisterBlendTree(new AnimationId("Move"), MovementDefinition());
            handle.SetParameter(0.75f);
            _controller.Play(new AnimationId("Move"), 1f);
            Assert.That(handle.Weight, Is.Zero);
            _controller.Pause();
            _controller.Layers[0].Mixer.Update(0.5f);
            Assert.That(handle.Weight, Is.Zero);
            _controller.Resume();
            _controller.Layers[0].Mixer.Update(0.5f);
            Assert.That(handle.Weight, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(handle.Root.ChildNodes[1].IsActive, Is.True);
            _controller.Stop();
            Assert.That(handle.PlaybackState, Is.EqualTo(AnimationPlaybackState.Stopped));
            _controller.Play(new AnimationId("Move"), 0f);
            Assert.That(handle.Root.GetChildWeight(0), Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(handle.Root.GetChildWeight(1), Is.EqualTo(0.75f).Within(0.0001f));
            Assert.That(handle.IsPlaying, Is.True);
        }

        [Test]
        public void BlendTree_CrossFadesWithClipsWithoutChangingOtherLayers()
        {
            var handle = _controller.RegisterBlendTree(new AnimationId("Move"), MovementDefinition());
            _controller.Layers[1].Play(new AnimationId("Upper"), 0f);
            _controller.Play(new AnimationId("Base"), 0f);
            _controller.Play(new AnimationId("Move"), 1f);
            _controller.Layers[0].Mixer.Update(0.5f);
            Assert.That(handle.Weight, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(_controller.GetState(new AnimationId("Base")).Weight, Is.EqualTo(0.5f).Within(0.0001f));
            _controller.Play(new AnimationId("Base"), 0f);
            Assert.That(handle.Weight, Is.Zero);
            Assert.That(handle.IsPlaying, Is.False);
            Assert.That(_controller.Layers[1].GetState(new AnimationId("Upper")).IsPlaying, Is.True);
        }

        [Test]
        public void BlendTree_RegistrationFailureReleasesPartialSubtree()
        {
            var count = _controller.Graph.Graph.GetPlayableCount();
            var childCount = _controller.Layers[0].Mixer.ChildNodes.Count;
            var invalid = new AnimationBlendTree1DDefinition(new[]
            {
                new AnimationBlendTreeSample1D(MovementDefinition(), 0f),
                new AnimationBlendTreeSample1D(new AnimationId("Missing"), 1f)
            });
            Assert.Throws<KeyNotFoundException>(() => _controller.RegisterBlendTree(new AnimationId("Broken"), invalid));
            Assert.That(_controller.Graph.Graph.GetPlayableCount(), Is.EqualTo(count));
            Assert.That(_controller.Layers[0].Mixer.ChildNodes.Count, Is.EqualTo(childCount));
            Assert.That(_controller.TryGetBlendTree(new AnimationId("Broken"), out _), Is.False);
        }

        [Test]
        public void BlendTree_CalculatorFailureReleasesPartialSubtree()
        {
            var count = _controller.Graph.Graph.GetPlayableCount();
            var invalid = new AnimationBlendTree2DDefinition(new[]
            {
                new AnimationBlendTreeSample2D(new AnimationId("Base"), Vector2.zero),
                new AnimationBlendTreeSample2D(new AnimationId("Upper"), Vector2.right)
            }, calculator: new ThrowingCalculator());
            Assert.Throws<InvalidOperationException>(() => _controller.RegisterBlendTree(new AnimationId("Broken"), invalid));
            Assert.That(_controller.Graph.Graph.GetPlayableCount(), Is.EqualTo(count));
            Assert.That(_controller.BlendTrees.Count, Is.Zero);
        }

        [Test]
        public void BlendTree_RejectsDuplicateKeysWrongParameterTypesAndClipOptions()
        {
            var definition = MovementDefinition();
            Assert.Throws<InvalidOperationException>(() => _controller.RegisterBlendTree(new AnimationId("Base"), definition));
            var tree = _controller.RegisterBlendTree(new AnimationId("Move"), definition, 1);
            Assert.Throws<InvalidOperationException>(() => _controller.RegisterBlendTree(new AnimationId("Move"), definition));
            Assert.Throws<ArgumentOutOfRangeException>(() => _controller.RegisterBlendTree(new AnimationId("BadLayer"), definition, -1));
            Assert.Throws<InvalidOperationException>(() => tree.SetParameter(Vector2.zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => tree.SetParameter(float.NaN));
            Assert.Throws<NotSupportedException>(() => _controller.Play(new AnimationPlaybackOptions(new AnimationId("Move"))));
            Assert.Throws<NotSupportedException>(() => tree.Root.CrossFade(0));
            Assert.False(_controller.Play(new AnimationId("Move"), 0f));
            Assert.True(_controller.Layers[1].Play(new AnimationId("Move"), 0f));
            Assert.That(_controller.Layers[1].Weight, Is.Zero);
            _controller.Layers[1].Stop();
            Assert.That(tree.IsPlaying, Is.False);
            _controller.ResetController();
            Assert.That(tree.IsValid, Is.False);
        }

        [Test]
        public void BlendTreeDefinitions_RejectInvalidSamplesBeforeCreatingPlayables()
        {
            Assert.Throws<ArgumentException>(() => new AnimationBlendTree1DDefinition(new[]
            {
                new AnimationBlendTreeSample1D(new AnimationId("Base"), 1f),
                new AnimationBlendTreeSample1D(new AnimationId("Upper"), 1f)
            }));
            Assert.Throws<ArgumentException>(() => new AnimationBlendTree1DDefinition(
                Array.Empty<AnimationBlendTreeSample1D>()));
            Assert.Throws<ArgumentException>(() => new AnimationBlendTree2DDefinition(new[]
            {
                new AnimationBlendTreeSample2D(new AnimationId("Base"), Vector2.zero),
                new AnimationBlendTreeSample2D(new AnimationId("Base"), Vector2.zero)
            }, calculator: new DirectionalBlendWeightCalculator2D()));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AnimationBlendTreeSample1D(new AnimationId("Base"), float.PositiveInfinity));
        }

        [Test]
        public void BlendTree1D_ClampsOutsideSamplesAndHandlesLargeFiniteRange()
        {
            var handle = _controller.RegisterBlendTree(new AnimationId("Range"), new AnimationBlendTree1DDefinition(new[]
            {
                new AnimationBlendTreeSample1D(new AnimationId("Base"), -float.MaxValue),
                new AnimationBlendTreeSample1D(new AnimationId("Upper"), float.MaxValue)
            }));
            Assert.That(handle.Root.GetChildWeight(0), Is.EqualTo(0.5f));
            handle.SetParameter(float.MaxValue);
            Assert.That(handle.Root.GetChildWeight(1), Is.EqualTo(1f));
            handle.SetParameter(-float.MaxValue);
            Assert.That(handle.Root.GetChildWeight(0), Is.EqualTo(1f));
        }

        [Test]
        public void DirectionalWeights_UncoveredDirectionUsesNearestSample()
        {
            var weights = new float[2];
            new DirectionalBlendWeightCalculator2D().Calculate(Vector2.left,
                new[] { Vector2.right, Vector2.up }, weights);
            Assert.That(weights, Is.EqualTo(new[] { 0f, 1f }));
        }

        private static AnimationBlendTree1DDefinition MovementDefinition() =>
            new AnimationBlendTree1DDefinition(new[]
            {
                new AnimationBlendTreeSample1D(new AnimationId("Base"), 0f),
                new AnimationBlendTreeSample1D(new AnimationId("Upper"), 1f)
            });

        private sealed class ThrowingCalculator : IBlendWeightCalculator2D
        {
            public void Calculate(Vector2 parameter, IReadOnlyList<Vector2> thresholds, IList<float> weights)
            {
                throw new InvalidOperationException("Test calculator failure.");
            }
        }

        /// <summary>推进底层采样头而不是执行显式定位，保留事件跨越区间。</summary>
        private void Sample(AnimationPlayableNode node, double time)
        {
            node.Output.SetTime(time);
            node.PostUpdate(0f);
            _controller.EventQueue.Flush();
        }

        [Test]
        public void A1_ReplayInFirstMarkerDiscardsQueuedTailAndCompletion()
        {
            var state = _controller.GetState(new AnimationId("Base"));
            state.AddMarker(new AnimationEventMarker("Hit", .25f));
            state.AddMarker(new AnimationEventMarker("Tail", .75f));
            var events = new List<string>();
            _controller.EventQueue.EventReceived += e => events.Add(e.Marker.Id);
            _controller.EventQueue.Completed += _ => events.Add("End");
            _controller.Play(new AnimationId("Base"), 0f);
            int first = state.PlayVersion;
            state.MarkerReached += _ => _controller.Play(new AnimationPlaybackOptions(new AnimationId("Base")) { RestartOnPlay = true });
            Sample(_controller.Layers[0].Mixer.CurrentNode, 1d);
            Assert.That(state.PlayVersion, Is.GreaterThan(first));
            Assert.That(events, Is.EqualTo(new[] { "Hit" }));
            Sample(_controller.Layers[0].Mixer.CurrentNode, 1d);
            Assert.That(events, Is.EqualTo(new[] { "Hit", "Hit", "Tail", "End" }));
        }

        [TestCase("complete")]
        [TestCase("stop")]
        [TestCase("rebind")]
        [TestCase("restart")]
        public void A2_PlaybackListenersRespectLifetime(string end)
        {
            var state = _controller.GetState(new AnimationId("Base"));
            state.AddMarker(new AnimationEventMarker("Hit", .2f));
            int local = 0, global = 0, completed = 0;
            _controller.EventQueue.EventReceived += _ => global++;
            _controller.Play(new AnimationId("Base"), 0f);
            state.MarkerReached += _ => local++;
            state.Completed += _ => completed++;
            _controller.Pause();
            _controller.Resume();
            Sample(_controller.Layers[0].Mixer.CurrentNode, .3d);
            Assert.AreEqual(1, local);
            if (end == "complete") Sample(_controller.Layers[0].Mixer.CurrentNode, 1d);
            if (end == "stop") _controller.Layers[0].Stop();
            if (end == "rebind")
            {
                _controller.BindLibrary(_library);
                Assert.IsFalse(state.IsValid);
                _controller.GetState(new AnimationId("Base")).AddMarker(new AnimationEventMarker("Hit", .2f));
            }
            _controller.Play(new AnimationPlaybackOptions(new AnimationId("Base")) { RestartOnPlay = true });
            Sample(_controller.Layers[0].Mixer.CurrentNode, 1d);
            Assert.AreEqual(1, local);
            Assert.AreEqual(2, global);
            Assert.AreEqual(end == "complete" ? 1 : 0, completed);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void A3_FadeOutMarkerPolicyIsPerState(bool allow)
        {
            _controller.AddClip(Entry("Other", WrapMode.Once));
            _controller.Layers[1].Play(new AnimationId("Upper"), 0f);
            _controller.Play(new AnimationId("Base"), 0f);
            var state = _controller.GetState(new AnimationId("Base"));
            var outgoing = _controller.Layers[0].Mixer.CurrentNode;
            state.RaiseEventsDuringFadeOut = allow;
            state.AddMarker(new AnimationEventMarker("Tail", .2f));
            int local = 0, global = 0;
            state.MarkerReached += _ => local++;
            _controller.EventQueue.EventReceived += _ => global++;
            _controller.Play(new AnimationId("Other"), 1f);
            Sample(outgoing, .4d);
            Assert.AreEqual(allow ? 1 : 0, global);
            Assert.AreEqual(global, local);
            _controller.Layers[0].Mixer.Update(1f);
            Assert.IsFalse(state.IsPlaying);
            Assert.IsTrue(_controller.Layers[1].GetState(new AnimationId("Upper")).IsPlaying);
            _controller.Play(new AnimationPlaybackOptions(new AnimationId("Base")) { RestartOnPlay = true });
            Sample(outgoing, .4d);
            Assert.AreEqual(allow ? 1 : 0, local);
        }

        [Test]
        public void B1_DuplicatePlayDoesNotExtendFadeOrPreventExplicitRestart()
        {
            var upper = _controller.Layers[1];
            var state = upper.GetState(new AnimationId("Upper"));
            var layer = upper.Mixer;
            upper.Play(new AnimationId("Upper"), 1f);
            layer.Update(.5f);
            state.Time = .3f;
            upper.Play(new AnimationId("Upper"), 1f);
            Assert.AreEqual(.5f, state.RemainingFadeDuration);
            Assert.AreEqual(.3f, state.Time);
            layer.Update(.5f);
            Assert.AreEqual(1f, state.Weight);
            upper.Play(new AnimationPlaybackOptions(new AnimationId("Upper")) { RestartOnPlay = true });
            Assert.Zero(state.Time);
            upper.Stop();
            upper.Play(new AnimationId("Upper"), 1f);
            layer.Update(.1f);
            upper.Play(new AnimationId("Upper"), .1f);
            layer.Update(.1f);
            Assert.AreEqual(1f, state.Weight);
        }

        [Test]
        public void B2_QueryFadeAndPlaybackSeconds()
        {
            _controller.AddClip(Entry("Other", WrapMode.Loop));
            _controller.Play(new AnimationId("Base"), 0f);
            var state = _controller.GetState(new AnimationId("Base"));
            state.Time = .5f;
            state.Speed = 2f;
            Assert.AreEqual(.25f, state.RemainingTime);
            state.Speed = 0f;
            Assert.AreEqual(float.PositiveInfinity, state.RemainingTime);
            _controller.Play(new AnimationId("Other"), 1f);
            var target = _controller.GetState(new AnimationId("Other"));
            Assert.AreEqual(float.PositiveInfinity, target.RemainingTime);
            _controller.Layers[0].Mixer.Update(.25f);
            Assert.IsTrue(target.IsCurrent && target.IsFadingIn && state.IsFadingOut);
            Assert.Zero(state.TargetWeight);
            Assert.AreEqual(1f, target.TargetWeight);
            _controller.Pause();
            _controller.Layers[0].Mixer.Update(.5f);
            Assert.AreEqual(.75f, state.RemainingFadeDuration);
            _controller.Resume();
            _controller.Layers[0].Mixer.Update(.75f);
            Assert.Zero(state.RemainingFadeDuration);
            Assert.IsFalse(state.IsFadingOut || target.IsFadingIn);
        }

        [Test]
        public void B3_ThirdClipContinuesFromCurrentWeights()
        {
            _controller.AddClip(Entry("B", WrapMode.Loop));
            _controller.AddClip(Entry("C", WrapMode.Loop));
            _controller.Layers[1].Play(new AnimationId("Upper"), 0f);
            _controller.Play(new AnimationId("Base"), 0f);
            _controller.Play(new AnimationId("B"), 1f);
            _controller.Layers[0].Mixer.Update(.25f);
            _controller.Play(new AnimationId("C"), 1f);
            _controller.Layers[0].Mixer.Update(.5f);
            Assert.AreEqual(.375f, _controller.GetState(new AnimationId("Base")).Weight);
            Assert.AreEqual(.125f, _controller.GetState(new AnimationId("B")).Weight);
            Assert.AreEqual(.5f, _controller.GetState(new AnimationId("C")).Weight);
            Assert.AreEqual(1f, _controller.Layers[1].GetState(new AnimationId("Upper")).Weight);
        }

        [Test]
        public void C1_SnapshotReportsFramesFadeAndLoopWrap()
        {
            var state = _controller.Layers[1].GetState(new AnimationId("Upper"));
            var hit = new AnimationEventMarker("Hit", .3f);
            state.AddMarker(hit);
            _controller.Layers[1].Play(new AnimationPlaybackOptions(new AnimationId("Upper")) { WrapMode = WrapMode.Loop, FadeDuration = 1f });
            _controller.Layers[1].Mixer.Update(.25f);
            state.Time = 1.5f;
            var snap = _controller.CaptureSnapshot().States.Single(s => s.Id == state.Id);
            Assert.AreEqual(1, snap.Layer);
            Assert.IsTrue(snap.IsCurrent);
            Assert.AreSame(hit, snap.NextMarker);
            Assert.AreEqual(.75f, snap.RemainingFadeDuration);
            Assert.AreEqual(Mathf.RoundToInt(_clip.frameRate), snap.TotalFrames);
            Assert.AreEqual(Mathf.FloorToInt(.5f * _clip.frameRate), snap.Frame);
            _controller.Layers[1].Play(new AnimationPlaybackOptions(new AnimationId("Upper")) { RestartOnPlay = true });
            Sample(_controller.Layers[1].Mixer.CurrentNode, 1d);
            Assert.IsNull(_controller.CaptureSnapshot().States.Single(s => s.Id == state.Id).NextMarker);
            Assert.Greater(state.PlayVersion, snap.PlayVersion);
            Assert.AreEqual(1.5f, snap.Time);
        }

        [Test]
        public void C2_MonitorLabelsAndOptInHistory()
        {
            var state = _controller.GetState(new AnimationId("Base"));
            state.AddMarker(new AnimationEventMarker("Hit", .3f));
            _controller.Play(new AnimationId("Base"), 0f);
            var node = _controller.Layers[0].Mixer.CurrentNode;
            string Label() => _controller.BuildMonitorLabelTable()[node.Output.GetHandle()];
            Assert.That(Label(), Does.Contain("Next:Hit").And.Contain("Base L0 v").And.Contain("F0/"));
            Sample(node, .4d);
            Assert.IsNull(state.LastMarker);
            state.TraceMarkers = true;
            _controller.Play(new AnimationPlaybackOptions(new AnimationId("Base")) { RestartOnPlay = true });
            Sample(node, .4d);
            Assert.That(Label(), Does.Contain("Last:Hit").And.Not.Contain("Next:Hit"));
            state.TraceMarkers = false;
            Assert.IsNull(state.LastMarker);
        }

        [TestCase(false, .25f)]
        [TestCase(true, .15625f)]
        public void D1_FadeCurveChangesOnlyWeights(bool smooth, float expected)
        {
            var options = new AnimationPlaybackOptions(new AnimationId("Upper")) { FadeDuration = 1f };
            if (smooth) options.FadeCurve = AnimationFadeCurve.SmoothStep;
            _controller.Layers[1].Play(options);
            var state = _controller.Layers[1].GetState(new AnimationId("Upper"));
            Assert.Zero(state.Weight);
            _controller.Layers[1].Mixer.Update(.25f);
            Assert.AreEqual(expected, state.Weight);
            Assert.AreEqual(.75f, state.RemainingFadeDuration);
            _controller.Layers[1].Mixer.Update(.75f);
            Assert.AreEqual(1f, state.Weight);
        }

        [Test]
        public void D2_SeekSkipsPastMarkersAndLoopCrossingsStayOrdered()
        {
            var state = _controller.GetState(new AnimationId("Base"));
            state.AddMarker(new AnimationEventMarker("B", .75f));
            state.AddMarker(new AnimationEventMarker("A", .25f));
            var calls = new List<string>();
            _controller.EventQueue.EventReceived += e => calls.Add(e.Marker.Id);
            _controller.Play(new AnimationPlaybackOptions(new AnimationId("Base")) { WrapMode = WrapMode.Loop });
            state.Time = .25f;
            Sample(_controller.Layers[0].Mixer.CurrentNode, 2.25d);
            Sample(_controller.Layers[0].Mixer.CurrentNode, 2.25d);
            Assert.That(calls, Is.EqualTo(new[] { "B", "A", "B", "A" }));
        }

        [Test]
        public void D3_MeasureWarmedMixerAndMarkerAllocations()
        {
            _controller.AddClip(Entry("Other", WrapMode.Loop));
            var layer = _controller.Layers[0].Mixer;
            var state = _controller.GetState(new AnimationId("Base"));
            _controller.GetState(new AnimationId("Other"));
            state.AddMarker(new AnimationEventMarker("Hit", .25f));
            int count = 0;
            _controller.EventQueue.EventReceived += _ => count++;
            void Cycle()
            {
                layer.CrossFade(1, 0f);
                layer.CrossFade(0, .1f);
                layer.Update(.1f);
                state.Time = 0f;
                Sample(layer.CurrentNode, .5d);
            }
            long start = GC.GetAllocatedBytesForCurrentThread();
            Cycle();
            long first = GC.GetAllocatedBytesForCurrentThread() - start;
            for (int i = 0; i < 16; i++) Cycle();
            start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 256; i++) Cycle();
            long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            Debug.Log($"PlayableAnimation D3: first={first} B, warmed 256 cycles={bytes} B, events={count}");
            Assert.AreEqual(273, count);
            Assert.Zero(bytes);
        }

        private void CompleteCurrentNode(AnimationStateHandle state)
        {
            state.Time = state.Length;
            _controller.Layers[state.Layer].Mixer.CurrentNode.PostUpdate(0f);
        }

        [Test]
        public void E2_DefaultsRestoreAfterPartialRequestAndCompletedOnceReplays()
        {
            _controller.Play(new AnimationPlaybackOptions(new AnimationId("Upper")) { Speed = 2f, NormalizedStartTime = .4f });
            var state = _controller.GetState(new AnimationId("Upper"));
            Assert.AreEqual(.4f, state.Time);
            Assert.AreEqual(2f, state.Speed);
            Assert.AreEqual(.15f, state.RemainingFadeDuration);
            CompleteCurrentNode(state);
            _controller.Play(new AnimationId("Upper"));
            Assert.Zero(state.Time);
            Assert.AreEqual(1f, state.Speed);
            Assert.True(state.IsPlaying);
        }

        [Test]
        public void E3_ExplicitZeroOverridesRuleAndNegativeDurationFails()
        {
            _controller.AddClip(TransitionTarget("Base"));
            _controller.Play(new AnimationId("Base"), 0f);
            Assert.Throws<InvalidOperationException>(() => _controller.Play(new AnimationId("Target"), -1f));
            _controller.Play(new AnimationId("Target"), 0f);
            Assert.AreEqual(1f, _controller.GetState(new AnimationId("Target")).Weight);
            Assert.AreEqual(2f, _controller.GetState(new AnimationId("Target")).Speed);
        }

        [Test]
        public void E4_DynamicRuleUsesOwnLayerAndPartialRequestsKeepCurve()
        {
            _controller.AddClip(TransitionTarget("Base"));
            _controller.Play(new AnimationId("Base"), 0f);
            _controller.Layers[1].Play(new AnimationId("Upper"), 0f);
            _controller.Play(new AnimationId("Target"));
            Assert.AreEqual(.4f, _controller.GetState(new AnimationId("Target")).RemainingFadeDuration);
            _controller.Play(new AnimationId("Base"), 0f);
            _controller.Play(new AnimationId("Target"), 1f);
            _controller.Layers[0].Mixer.Update(.25f);
            Assert.AreEqual(.15625f, _controller.GetState(new AnimationId("Target")).Weight);
            Assert.AreEqual(1f, _controller.Layers[1].GetState(new AnimationId("Upper")).Weight);
            _controller.Layers[0].Stop();
            _controller.Play(new AnimationId("Target"));
            Assert.AreEqual(.8f, _controller.GetState(new AnimationId("Target")).RemainingFadeDuration);
        }

        [Test]
        public void E5_InvalidEntriesFailBeforeReplacingBindings()
        {
            var original = _controller.GetState(new AnimationId("Base"));
            ((List<AnimationClipConfig>)_library.Entries).Add(new AnimationClipConfig(new AnimationId("Broken"), _clip, default));
            Assert.Throws<InvalidOperationException>(() => _controller.BindLibrary(_library));
            Assert.True(original.IsValid);
            Assert.Throws<InvalidOperationException>(() => _controller.AddClip(TransitionTarget(" ")));
            _controller.AddClip(TransitionTarget("Future"));
            _controller.AddClip(Entry("Future", WrapMode.Loop));
            _controller.Layers[1].Play(new AnimationId("Future"), 0f);
            _controller.Play(new AnimationId("Target"));
            Assert.AreEqual(.8f, _controller.GetState(new AnimationId("Target")).RemainingFadeDuration);
            _controller.Layers[1].Play(new AnimationId("Target"));
            Assert.AreEqual(.4f, _controller.Layers[1].CurrentState.RemainingFadeDuration);
            var invalid = TransitionTarget("Base").Defaults;
            invalid.TransitionRules = new[] { invalid.TransitionRules[0], invalid.TransitionRules[0] };
            Assert.NotNull(invalid.ValidationError(new AnimationId("Target")));
            invalid.TransitionRules = null;
            invalid.FadeCurve = (AnimationFadeCurve)99;
            Assert.NotNull(invalid.ValidationError(new AnimationId("Target")));
            invalid.FadeCurve = AnimationFadeCurve.Linear;
            invalid.Speed = float.NaN;
            Assert.NotNull(invalid.ValidationError(new AnimationId("Target")));
        }

        [Test]
        public void E6_PreviewWindowUsesLiveRulesAndReleasesCopy()
        {
            var library = AssetDatabase.LoadAssetAtPath<AnimationClipLibrary>("Assets/AssetRaw/Actor/Animations/Common/MechCommonClips.asset");
            var type = Type.GetType("TEngine.Extensions.Editor.Animation.ClipPreviewWindow, TEngine.Extensions.Editor", true);
            var window = (EditorWindow)ScriptableObject.CreateInstance(type);
            Animator copy = null;
            try
            {
                window.ShowUtility();
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                type.GetMethod("SetLibrary", flags).Invoke(window, new object[] { library });
                type.GetMethod("SetModel", flags).Invoke(window, new object[] { _owner });
                var root = window.rootVisualElement;
                root.Q<DropdownField>("previous-action").value = "动作：Common.Run";
                StringAssert.Contains("SmoothStep", root.Q<Label>("resolved-transition").text);
                var session = type.GetField("_session", flags).GetValue(window);
                var preview = session.GetType();
                copy = (Animator)preview.GetProperty("Animator").GetValue(session);
                Assert.AreNotSame(_owner.GetComponent<Animator>(), copy);
                _controller.BindLibrary(library);
                _controller.Play(new AnimationId("Common.Run"), 0f);
                _controller.Play(new AnimationId("Common.Idle"));
                Assert.AreEqual(.25f, _controller.GetState(new AnimationId("Common.Idle")).RemainingFadeDuration);
                _controller.Layers[0].Mixer.Update(.0625f);
                root.Q<Slider>("clip-time").value = .35f + .0625f;
                Assert.AreEqual(.15625f, (float)preview.GetProperty("TargetWeight").GetValue(session), .0001f);
                Assert.AreEqual(_controller.GetState(new AnimationId("Common.Run")).Weight, (float)preview.GetProperty("PreviousWeight").GetValue(session), .0001f);
                type.GetMethod("TogglePlayback", flags).Invoke(window, null);
                Assert.AreEqual("暂停", root.Q<Button>("clip-play").text);
                type.GetMethod("TogglePlayback", flags).Invoke(window, null);
                Assert.AreEqual("播放", root.Q<Button>("clip-play").text);
                preview.GetProperty("Loop").SetValue(session, true);
                float duration = (float)preview.GetProperty("Duration").GetValue(session);
                Assert.True((bool)preview.GetMethod("Tick").Invoke(session, new object[] { duration }));
                Assert.AreEqual(.15625f, (float)preview.GetProperty("TargetWeight").GetValue(session), .0001f);
            }
            finally { window.Close(); }
            Assert.True(copy == null);
        }

        [Test]
        public void E7_AllProjectLibrariesBindAndCombatActionsTerminate()
        {
            var guids = AssetDatabase.FindAssets("t:AnimationClipLibrary", new[] { "Assets/AssetRaw/Actor/Animations", "Assets/Scenes/MechAnimationLab" });
            Assert.AreEqual(7, guids.Length);
            int count = 0;
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var library = AssetDatabase.LoadAssetAtPath<AnimationClipLibrary>(path);
                _controller.BindLibrary(library);
                foreach (var entry in library.Entries)
                {
                    count++;
                    Assert.AreEqual(1f, entry.Defaults.Speed, entry.Id.Value);
                    var key = entry.Id.Value;
                    if (!path.StartsWith("Assets/AssetRaw/")) continue;
                    if (key.EndsWith(".Idle") && key != "Common.Idle")
                    {
                        _controller.Layers[1].Play(entry.Id, 0f);
                        Assert.AreEqual(1, _controller.Layers[1].CurrentState.Layer, key);
                    }
                    if (key.EndsWith(".Fire") || key.Contains(".Attack") || key == "Common.Hit" || key == "Common.Death")
                    {
                        Assert.AreEqual(WrapMode.Once, entry.Defaults.WrapMode, key);
                        _controller.Play(entry.Id);
                        var state = _controller.GetState(entry.Id);
                        Assert.AreEqual(0, state.Layer, key);
                        CompleteCurrentNode(state);
                        Assert.True(state.IsComplete, key);
                    }
                }
            }
            Assert.AreEqual(28, count);
        }

        [Test]
        public void F2_OnlyExplicitAccessCreatesLayersAndStates()
        {
            var layers = _controller.Layers;
            Assert.AreEqual(1, layers.Count);
            Assert.IsFalse(layers.TryGet(4, out _));
            Assert.IsTrue(_controller.HasClip(new AnimationId("Base")));
            Assert.IsFalse(_controller.TryGetState(new AnimationId("Base"), out _));
            Assert.IsEmpty(layers[0].Mixer.ChildNodes);
            Assert.AreEqual(1, layers.Count);
            Assert.Throws<ArgumentOutOfRangeException>(() => { _ = layers[-1]; });
            Assert.Throws<ArgumentOutOfRangeException>(() => { _ = layers[int.MaxValue]; });
            var layer = layers[4];
            Assert.AreEqual(5, layers.Count);
            Assert.AreSame(layer, layers[4]);
            Assert.IsTrue(layers.TryGet(3, out var third));
            Assert.Zero(third.Weight);
            Assert.AreEqual(5, layers.Add().Index);
            layer.Play(new AnimationId("Base"), 0f);
            Assert.IsFalse(_controller.TryGetState(new AnimationId("Base"), out _));
            Assert.AreSame(layer.CurrentState, layer.GetState(new AnimationId("Base")));
            Assert.AreEqual(1, layer.Mixer.ChildNodes.Count);
        }

        [Test]
        public void F3_GrowingAndRebindingPreserveLayerSettings()
        {
            var mask = new AvatarMask();
            try
            {
                var upper = _controller.Layers[1];
                upper.Mask = mask;
                upper.IsAdditive = true;
                upper.Weight = .6f;
                upper.Play(new AnimationId("Base"), 0f);
                var old = upper.CurrentState;
                old.Time = .35f;
                _controller.Layers.Add();
                Assert.AreEqual(.35f, old.Time);
                Assert.AreSame(old, upper.CurrentState);
                _controller.BindLibrary(_library);
                Assert.False(old.IsValid);
                Assert.AreSame(upper, _controller.Layers[1]);
                Assert.AreSame(mask, upper.Mask);
                Assert.True(upper.IsAdditive);
                Assert.AreEqual(.6f, upper.Weight);
                Assert.Null(upper.CurrentId);
                Assert.IsEmpty(upper.States);
                _controller.ResetController();
                Assert.Throws<ObjectDisposedException>(() => upper.GetState(new AnimationId("Base")));
                Assert.False(_controller.IsInitialized);
            }
            finally { Object.DestroyImmediate(mask); }
        }

        [Test]
        public void F4_SameClipHasIndependentTimeSpeedMarkersAndCompletion()
        {
            var upper = _controller.Layers[1];
            _controller.Play(new AnimationId("Base"), 0f);
            upper.Play(new AnimationPlaybackOptions(new AnimationId("Base")) { Speed = 2f, FadeDuration = 0f });
            var a = _controller.GetState(new AnimationId("Base"));
            var b = upper.CurrentState;
            Assert.AreNotSame(a, b);
            Assert.AreEqual(1f, a.Speed);
            Assert.AreEqual(2f, b.Speed);
            var calls = new List<string>();
            a.AddMarker(new AnimationEventMarker("A", .2f));
            b.AddMarker(new AnimationEventMarker("B", .3f));
            a.MarkerReached += r => calls.Add("0" + r.Marker.Id);
            b.MarkerReached += r => calls.Add("1" + r.Marker.Id);
            a.Completed += _ => calls.Add("end0");
            b.Completed += _ => calls.Add("end1");
            Sample(upper.Mixer.CurrentNode, 1d);
            Assert.Zero(a.Time);
            Assert.IsTrue(a.IsPlaying);
            Sample(_controller.Layers[0].Mixer.CurrentNode, 1d);
            CollectionAssert.AreEqual(new[] { "1B", "end1", "0A", "end0" }, calls);
            int version = a.PlayVersion;
            upper.Play(new AnimationId("Base"), 0f);
            Assert.AreEqual(version, a.PlayVersion);
            Assert.True(a.IsComplete);
        }

        [Test]
        public void F4_OneCatalogLeaseSharedAcrossLayersIsReleasedOnce()
        {
            var catalog = ScriptableObject.CreateInstance<AnimationClipCatalog>();
            try
            {
                var entry = new AnimationClipCatalogEntry();
                SetField(entry, "_animationId", "Shared");
                SetField(entry, "_defaults", _library.Entries[0].Defaults);
                ((List<AnimationClipCatalogEntry>)catalog.Entries).Add(entry);
                var provider = new SharedProvider { Clip = _clip };
                _controller.BindCatalogAsync(catalog, provider).GetAwaiter().GetResult();
                _controller.Play(new AnimationId("Shared"));
                _controller.Layers[1].Play(new AnimationId("Shared"));
                Assert.AreEqual(1, provider.Loads);
                _controller.Play(_clip);
                _controller.Layers[1].Play(new AnimationClipConfig(_clip));
                Assert.AreEqual(1, _controller.CaptureSnapshot().LeaseCount);
                _controller.Layers[1].Stop();
                Assert.Zero(provider.Releases);
                _controller.BindLibrary(_library);
                _controller.ResetController();
                Assert.AreEqual(1, provider.Releases);
            }
            finally { Object.DestroyImmediate(catalog); }
        }

        private sealed class SharedProvider : IAnimationClipProvider
        {
            public AnimationClip Clip;
            public int Loads, Releases;
            public UniTask<AnimationClipLease> LoadAsync(AnimationClipCatalogEntry entry, CancellationToken cancellationToken)
            {
                Loads++;
                return UniTask.FromResult(new AnimationClipLease(entry.Id, Clip, () => Releases++));
            }
        }

        [Test]
        public void F6_LayerFadeAndClipFadeOverlapPauseAndReverse()
        {
            var layer = _controller.Layers[1];
            layer.Play(new AnimationPlaybackOptions(new AnimationId("Base")) { FadeDuration = 2f, WrapMode = WrapMode.Loop });
            layer.StartFade(1f, 1f);
            _controller.Evaluate(0f);
            _controller.Evaluate(.25f);
            Assert.AreEqual(.25f, layer.Weight);
            Assert.AreEqual(.125f, layer.CurrentState.Weight);
            layer.StartFade(1f, 1f);
            Assert.AreEqual(.75f, layer.RemainingFadeDuration);
            _controller.Pause();
            _controller.Evaluate(.5f);
            Assert.AreEqual(.25f, layer.Weight);
            _controller.Resume();
            layer.StartFade(0f, .5f);
            _controller.Evaluate(.25f);
            Assert.AreEqual(.125f, layer.Weight);
            _controller.Evaluate(.25f);
            Assert.Zero(layer.Weight);
            Assert.True(layer.CurrentState.IsPlaying);
            layer.StartFade(1f, 0f);
            Assert.AreEqual(1f, layer.Weight);
            layer.StartFade(0f, 1f);
            layer.Weight = .7f;
            _controller.Evaluate(.5f);
            Assert.AreEqual(.7f, layer.Weight);
            Assert.Zero(layer.RemainingFadeDuration);
        }

        [Test]
        public void F7_TreeSourceRuleBelongsOnlyToThePlayingLayer()
        {
            _controller.RegisterBlendTree(new AnimationId("Move"), MovementDefinition(), 1);
            _controller.AddClip(TransitionTarget("Move"));
            var upper = _controller.Layers[1];
            upper.Play(new AnimationId("Move"), 0f);
            Assert.AreEqual(new AnimationId("Move"), upper.CurrentId);
            _controller.Play(new AnimationId("Target"));
            upper.Play(new AnimationId("Target"));
            Assert.AreEqual(.8f, _controller.Layers[0].CurrentState.RemainingFadeDuration);
            Assert.AreEqual(.4f, upper.CurrentState.RemainingFadeDuration);
            Assert.IsNull(upper.CurrentBlendTree);
            upper.Play(new AnimationId("Move"), 0f);
            _controller.Stop();
            Assert.IsNull(upper.CurrentId);
        }

        [Test]
        public void F8_SameKeyLabelsAndSnapshotsIdentifyBothLayers()
        {
            _controller.Play(new AnimationId("Base"), 0f);
            _controller.Layers[1].Play(new AnimationId("Base"), 0f);
            _controller.Layers[1].StartFade(1f, .5f);
            var labels = _controller.BuildMonitorLabelTable().Values;
            Assert.True(labels.Any(label => label.Contains("Base L0")));
            Assert.True(labels.Any(label => label.Contains("Base L1")));
            Assert.True(labels.Any(label => label.Contains("Layer 1") && label.Contains("→")));
            CollectionAssert.AreEquivalent(new[] { 0, 1 }, _controller.CaptureSnapshot().States.Select(s => s.Layer));
        }

        [Test]
        public void F10_MeasureFirstUseAndRepeatedPlay()
        {
            var layers = _controller.Layers;
            var graph = _controller.Graph.Graph;
            int bound = graph.GetPlayableCount();
            long start = GC.GetAllocatedBytesForCurrentThread();
            var layer = layers[1];
            layer.Play(new AnimationId("Base"), 0f);
            long first = GC.GetAllocatedBytesForCurrentThread() - start;
            int created = graph.GetPlayableCount();
            for (int i = 0; i < 16; i++) layer.Play(new AnimationId("Base"), 0f);
            start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 256; i++) layer.Play(new AnimationId("Base"), 0f);
            long warmed = GC.GetAllocatedBytesForCurrentThread() - start;
            Debug.Log($"PlayableAnimation F10: bound={bound}, first={created} ({first} B), repeated={graph.GetPlayableCount()} ({warmed} B / 256)");
            Assert.AreEqual(2, bound);
            Assert.AreEqual(bound + 2, created);
            Assert.AreEqual(created, graph.GetPlayableCount());
            Assert.Zero(warmed);
        }

        private AnimationClipConfig TransitionTarget(string from) => new AnimationClipConfig(new AnimationId("Target"), _clip,
            new AnimationPlaybackDefaults { WrapMode = WrapMode.Loop, Speed = 2f, FadeDuration = .8f,
                TransitionRules = new[] { new AnimationTransitionRule { FromId = new AnimationId(from), FadeDuration = .4f, FadeCurve = AnimationFadeCurve.SmoothStep } } });

        private AnimationClipConfig Entry(string key, WrapMode mode) => new AnimationClipConfig(new AnimationId(key), _clip,
            new AnimationPlaybackDefaults { WrapMode = mode, Speed = 1f, FadeDuration = .15f });

        private void AddEntry(string key) =>
            ((List<AnimationClipConfig>)_library.Entries).Add(Entry(key, WrapMode.Once));

        private static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(target, value);
        }

        private sealed class ResettingProvider : IAnimationClipProvider
        {
            private readonly PlayableAnimationController _controller;
            private readonly AnimationClipLease _lease;

            public ResettingProvider(PlayableAnimationController controller, AnimationClipLease lease)
            {
                _controller = controller;
                _lease = lease;
            }

            public UniTask<AnimationClipLease> LoadAsync(AnimationClipCatalogEntry entry,
                CancellationToken cancellationToken = default)
            {
                _controller.ResetController();
                return UniTask.FromResult(_lease);
            }
        }
    }
}
