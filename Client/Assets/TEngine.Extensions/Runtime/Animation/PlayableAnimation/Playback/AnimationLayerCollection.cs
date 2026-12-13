using System;
using System.Collections.Generic;

namespace TEngine.Extensions.PlayableAnimation
{
    /// <summary>索引按需补齐；诊断和存在性检查使用 TryGet，不改变播放图。</summary>
    public sealed class AnimationLayerCollection
    {
        private readonly PlayableAnimationController _owner;
        private readonly AnimationLayerMixerNode _root;
        private readonly List<AnimationLayer> _items = new List<AnimationLayer>();

        internal AnimationLayerCollection(PlayableAnimationController owner, AnimationLayerMixerNode root)
        {
            _owner = owner;
            _root = root;
            Add();
        }

        public int Count => _items.Count;

        public AnimationLayer this[int index]
        {
            get
            {
                // 防止误传资源 ID 导致一次创建大量原生节点，不限制逐层追加。
                if (index < 0 || index - Count >= 256) throw new ArgumentOutOfRangeException(nameof(index));
                while (index >= Count) Add();
                return _items[index];
            }
        }

        public bool TryGet(int index, out AnimationLayer layer)
        {
            layer = (uint)index < (uint)Count ? _items[index] : null;
            return layer != null;
        }

        public AnimationLayer Add()
        {
            if (_root.IsDisposed) throw new ObjectDisposedException(nameof(AnimationLayerCollection));
            var mixer = new AnimationMixerNode(_owner.Graph.Graph);
            int index = _root.AddLayer(mixer, Count == 0 ? 1f : 0f);
            var layer = new AnimationLayer(_owner, _root, mixer, index);
            _items.Add(layer);
            return layer;
        }

        internal void ClearBindings()
        {
            foreach (var layer in _items) layer.ClearBindings();
        }

        internal void CancelFades()
        {
            foreach (var layer in _items) layer.CancelFade();
        }

        internal void UpdateFades(float deltaTime)
        {
            foreach (var layer in _items) layer.UpdateFade(deltaTime);
        }
    }
}
