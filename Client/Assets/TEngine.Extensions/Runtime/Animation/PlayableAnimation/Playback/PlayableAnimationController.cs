using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Playables;

namespace TEngine.Extensions.PlayableAnimation
{
    /// <summary>
    /// 将动画集合绑定到 Animator，按动画标识或播放配置播放，并管理层、Graph 和资源释放。
    /// </summary>
    [RequireComponent(typeof(Animator))]
    [DisallowMultipleComponent]
    public sealed class PlayableAnimationController : MonoBehaviour
    {
        [SerializeField]
        private Animator _animator;

        [SerializeField]
        private AnimationClipLibrary _library;

        private readonly Dictionary<AnimationId, AnimationClipConfig> _bindings = new();
        private readonly Dictionary<AnimationId, AnimationBlendTreeHandle> _blendTrees =
            new Dictionary<AnimationId, AnimationBlendTreeHandle>();
        private AnimationLayerCollection _layers;

        private PlayableAnimationGraph _graph;
        private AnimationLayerMixerNode _layerMixer;
        private AnimationResetContext _resetContext;
        private CancellationTokenSource _lifecycleCancellation;
        private int _bindingVersion;
        private bool _initialized;
        private bool _isUpdating;

        public AnimationEventQueue EventQueue { get; } =
            new AnimationEventQueue();

        public PlayableAnimationGraph Graph => _graph;

        public IReadOnlyDictionary<AnimationId, AnimationBlendTreeHandle> BlendTrees => _blendTrees;

        public AnimationLayerCollection Layers
        {
            get { EnsureInitialized(); return _layers; }
        }

        public bool IsInitialized => _initialized;

        public IReadOnlyDictionary<PlayableHandle, string>
            BuildMonitorLabelTable()
        {
            var labels = new Dictionary<PlayableHandle, string>();
            if (_graph == null || !_graph.Graph.IsValid() || _layerMixer == null)
            {
                return labels;
            }

            labels[_layerMixer.Output.GetHandle()] = "LayerMixer [Root]";
            for (int layerIndex = 0;
                 layerIndex < _layerMixer.Layers.Count;
                 layerIndex++)
            {
                var layer = _layerMixer.Layers[layerIndex];
                labels[layer.Output.GetHandle()] =
                    $"Layer {layerIndex} [Weight={_layers[layerIndex].Weight:F2} → {_layers[layerIndex].TargetWeight:F2}]";

                for (int childIndex = 0;
                     childIndex < layer.ChildNodes.Count;
                     childIndex++)
                {
                    var child = layer.ChildNodes[childIndex];
                    var clipNode = child as AnimationClipNode;
                    var key = clipNode == null ||
                              !clipNode.Id.IsValid
                        ? child.GetType().Name
                        : clipNode.Id.Value;
                    labels[child.Output.GetHandle()] = child is AnimationClipNode { StateHandle: { } handle }
                        ? new AnimationStateSnapshot(handle).MonitorLabel()
                        : $"{key} [Weight={child.Weight:F2}]";
                }
            }

            foreach (var tree in _blendTrees.Values)
                AddTreeMonitorLabels(tree.Node, $"{tree.Id} L{tree.Layer}", labels);
            return labels;
        }

        private static void AddTreeMonitorLabels(AnimationPlayableNode node, string path,
            Dictionary<PlayableHandle, string> labels)
        {
            if (node.IsDisposed) return;
            var clip = node as AnimationClipNode;
            labels[node.Output.GetHandle()] =
                $"{path} [{(clip == null ? node.GetType().Name : clip.Id.Value)}, Weight={node.Weight:F2}]";
            if (!(node is AnimationMixerNode mixer)) return;
            for (int i = 0; i < mixer.ChildNodes.Count; i++)
                AddTreeMonitorLabels(mixer.ChildNodes[i], $"{path}/{i}", labels);
        }

        public AnimationSnapshot CaptureSnapshot()
        {
            var states = new List<AnimationStateSnapshot>();
            for (int i = 0; i < (_layers?.Count ?? 0); i++)
                foreach (var child in _layers[i].Mixer.ChildNodes)
                    if (child is AnimationClipNode { StateHandle: { } state })
                        states.Add(new AnimationStateSnapshot(state));
            var trees = new List<AnimationBlendTreeSnapshot>(_blendTrees.Count);
            foreach (var tree in _blendTrees.Values)
                trees.Add(new AnimationBlendTreeSnapshot(tree));

            var graph = _graph;
            var playableRootCount = graph == null || !graph.Graph.IsValid()
                ? 0
                : graph.Graph.GetRootPlayableCount();

            return new AnimationSnapshot(
                graph == null ? string.Empty : graph.GraphName,
                graph == null
                    ? DirectorUpdateMode.Manual
                    : graph.UpdateMode,
                graph != null && graph.IsPlaying,
                graph == null || graph.IsDisposed,
                playableRootCount,
                states.Count,
                _bindings.Count,
                EventQueue.Count,
                states,
                trees);
        }

        private void Awake()
        {
            Initialize();
        }

        private void OnEnable()
        {
            Initialize();
        }

        private void Update()
        {
            Evaluate(Time.deltaTime);
        }

        private void OnDisable()
        {
            ResetController();
        }

        private void OnDestroy()
        {
            ResetController();
            EventQueue.ClearSubscribers();
        }

        public void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            if (_animator == null)
            {
                _animator = GetComponent<Animator>();
            }

            if (_animator == null)
            {
                throw new InvalidOperationException(
                    "PlayableAnimationController 需要 Animator。");
            }

            _resetContext = new AnimationResetContext();
            _lifecycleCancellation = new CancellationTokenSource();
            _graph = new PlayableAnimationGraph(
                _animator,
                name + ".PlayableAnimation",
                DirectorUpdateMode.Manual);
            _layerMixer = new AnimationLayerMixerNode(_graph.Graph);
            _layers = new AnimationLayerCollection(this, _layerMixer);
            _graph.SetRoot(_layerMixer);
            _initialized = true;

            if (_library != null)
            {
                BindLibrary(_library);
            }
        }

        public bool HasClip(AnimationId key) => _bindings.ContainsKey(key);

        internal AnimationClipConfig GetBinding(AnimationId key) => _bindings[key];

        /// <summary>同名独立配置不能借用已绑定状态。</summary>
        internal bool IsRegistered(AnimationClipConfig clip) => clip.Id.IsValid
            && _bindings.TryGetValue(clip.Id, out var registered) && ReferenceEquals(clip, registered);

        public bool TryGetState(AnimationId key, out AnimationStateHandle state)
        {
            state = null;
            return _initialized && _layers[0].TryGetState(key, out state);
        }

        public AnimationStateHandle GetState(AnimationId key) => Layers[0].GetState(key);

        /// <summary>在绑定资源后注册树。树与 Clip 共用 Id 空间；重绑、禁用和 Reset 时一起失效。</summary>
        public AnimationBlendTreeHandle RegisterBlendTree(AnimationId animationId,
            AnimationBlendTreeDefinition definition, int layer = 0)
        {
            if (!animationId.IsValid)
                throw new ArgumentException("树 Id 不能为空。", nameof(animationId));
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            EnsureInitialized();
            if (HasClip(animationId) || _blendTrees.ContainsKey(animationId))
                throw new InvalidOperationException($"重复动画 Id：{animationId}");

            var targetLayer = _layers[layer].Mixer;
            var node = definition.CreateNode(_graph.Graph, key => GetBinding(key).Clip);
            try
            {
                targetLayer.AddChild(node);
                var handle = new AnimationBlendTreeHandle(animationId, layer, node);
                _blendTrees.Add(animationId, handle);
                return handle;
            }
            catch
            {
                node.Dispose();
                throw;
            }
        }

        public bool TryGetBlendTree(AnimationId animationId, out AnimationBlendTreeHandle tree) =>
            _blendTrees.TryGetValue(animationId, out tree);

        public AnimationBlendTreeHandle GetBlendTree(AnimationId animationId)
        {
            if (!TryGetBlendTree(animationId, out var tree))
                throw new KeyNotFoundException($"未注册混合树：{animationId}");
            return tree;
        }

        public void SetBlendTreeParameter(AnimationId animationId, float parameter) =>
            GetBlendTree(animationId).SetParameter(parameter);

        public void SetBlendTreeParameter(AnimationId animationId, Vector2 parameter) =>
            GetBlendTree(animationId).SetParameter(parameter);

        public void BindLibrary(AnimationClipLibrary library)
        {
            if (library == null)
            {
                throw new ArgumentNullException(nameof(library));
            }

            EnsureInitialized();
            var keys = new HashSet<AnimationId>();
            for (int i = 0; i < library.Entries.Count; i++)
            {
                var entry = library.Entries[i];
                if (entry == null) throw new InvalidOperationException($"{library.name}.Entries[{i}] 为空");
                ValidateEntry(entry);
                if (!keys.Add(entry.Id)) throw new InvalidOperationException($"重复动画 Id：{entry.Id}");
            }
            _bindingVersion++;
            ClearBoundAnimations();
            foreach (var entry in library.Entries) BindEntry(entry);
        }

        /// <summary>追加完整条目，不丢失来源规则，也不替换已有绑定。</summary>
        public void AddClip(AnimationClipConfig entry)
        {
            EnsureInitialized();
            ValidateEntry(entry);
            BindEntry(entry);
        }

        private void ValidateEntry(AnimationClipConfig entry)
        {
            var error = entry.BindingError();
            if (error != null) throw new InvalidOperationException($"{entry.Id}：{error}");
        }

        private void BindEntry(AnimationClipConfig entry) =>
            AddAnimation(new AnimationClipLease(entry.Id, entry.Clip), entry);

        public async UniTask BindCatalogAsync(
            AnimationClipCatalog catalog,
            IAnimationClipProvider provider,
            CancellationToken cancellationToken = default)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            if (provider == null)
            {
                throw new ArgumentNullException(nameof(provider));
            }

            EnsureInitialized();
            var bindingVersion = ++_bindingVersion;
            ClearBoundAnimations();
            using var linkedCancellation =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken,
                    _lifecycleCancellation.Token);
            var requestToken = linkedCancellation.Token;
            var pendingLeases = new List<AnimationClipLease>();

            try
            {
                for (int i = 0; i < catalog.Entries.Count; i++)
                {
                    requestToken.ThrowIfCancellationRequested();
                    var entry = catalog.Entries[i];
                    if (entry == null) throw new InvalidOperationException($"{catalog.name}.Entries[{i}] 为空");
                    var error = entry.Defaults.ValidationError(entry.Id);
                    if (error != null) throw new InvalidOperationException($"{entry.Id}：{error}");

                    var lease = await provider.LoadAsync(
                        entry,
                        requestToken);
                    if (lease == null)
                    {
                        throw new InvalidOperationException(
                            $"Provider 返回空 Lease：{entry.Id}");
                    }

                    pendingLeases.Add(lease);
                    requestToken.ThrowIfCancellationRequested();
                    if (bindingVersion != _bindingVersion)
                    {
                        throw new OperationCanceledException(requestToken);
                    }

                    AddAnimation(lease, new AnimationClipConfig(lease.Id, lease.Clip, entry.Defaults));
                    pendingLeases.Remove(lease);
                }
            }
            catch (Exception exception)
            {
                for (int i = 0; i < pendingLeases.Count; i++)
                {
                    pendingLeases[i].Release();
                }

                if (_initialized && bindingVersion == _bindingVersion)
                {
                    ClearBoundAnimations();
                }

                if (!(exception is OperationCanceledException))
                {
                    Log.Error(
                        $"动画目录绑定失败，Controller：{name}，异常：{exception}");
                }

                throw;
            }
        }

        public bool Play(AnimationId key, float? fadeDuration = null) => Layers[0].Play(key, fadeDuration);
        public bool Play(string id, float? fadeDuration = null) => Layers[0].Play(id, fadeDuration);
        public bool Play(AnimationClip clip, float? fadeDuration = null) => Layers[0].Play(clip, fadeDuration);
        public bool Play(AnimationClipConfig transition, float? fadeDuration = null) => Layers[0].Play(transition, fadeDuration);
        public bool Play(AnimationStateHandle state, float? fadeDuration = null) => Layers[0].Play(state, fadeDuration);

        /// <summary>将播放配置应用到 Clip 状态并切换；未知 Id 返回 false，树 Id 抛出 NotSupportedException。</summary>
        public bool Play(AnimationPlaybackOptions request) => Layers[0].Play(request);

        public void Pause()
        {
            _graph?.Pause();
        }

        /// <summary>恢复暂停的层；不改变时间或已完成状态。</summary>
        public void Resume()
        {
            EnsureInitialized();
            _graph.Play();
        }

        public void Stop()
        {
            _layers?.CancelFades();
            _graph?.Stop();
            EventQueue.Clear();
        }

        public void Evaluate(float deltaTime)
        {
            if (!_initialized || _isUpdating || _graph == null)
            {
                return;
            }

            _isUpdating = true;
            try
            {
                if (_graph.IsPlaying) _layers.UpdateFades(deltaTime);
                _graph.Evaluate(deltaTime);
                EventQueue.Flush();
            }
            finally
            {
                _isUpdating = false;
            }
        }

        public void ResetController()
        {
            if (!_initialized)
            {
                return;
            }

            _graph.Stop();
            _bindingVersion++;
            _lifecycleCancellation?.Cancel();
            EventQueue.Clear();
            ClearBoundAnimations();
            _graph.Dispose();
            _graph = null;
            _layerMixer = null;
            _layers = null;
            _resetContext?.Dispose();
            _resetContext = null;
            _lifecycleCancellation?.Dispose();
            _lifecycleCancellation = null;
            _initialized = false;
        }

        private void AddAnimation(AnimationClipLease lease, AnimationClipConfig transition)
        {
            if (HasClip(lease.Id) || _blendTrees.ContainsKey(lease.Id))
            {
                throw new InvalidOperationException(
                    $"重复动画 Id：{lease.Id}");
            }

            _resetContext.Track(lease);
            _bindings.Add(lease.Id, transition);
        }

        private void ClearBoundAnimations()
        {
            EventQueue.Clear();
            _layers.ClearBindings();
            _blendTrees.Clear();
            _bindings.Clear();
            _resetContext?.Reset();
        }

        private void EnsureInitialized()
        {
            if (!_initialized)
            {
                Initialize();
            }
        }
    }
}
