using System;
using UnityEngine;

namespace TEngine.Extensions.PlayableAnimation
{
    /// <summary>
    /// 保存已加载 Clip 及其释放回调，Release 或 Dispose 时执行一次资源归还。
    /// </summary>
    public sealed class AnimationClipLease : IDisposable
    {
        private Action _release;
        private bool _isReleased;

        public AnimationClipLease(
            AnimationId animationId,
            AnimationClip clip,
            Action release = null)
        {
            if (!animationId.IsValid)
            {
                throw new ArgumentException(
                    "动画 Id 不能为空。",
                    nameof(animationId));
            }

            Id = animationId;
            Clip = clip != null
                ? clip
                : throw new ArgumentNullException(nameof(clip));
            _release = release;
        }

        /// <summary>
        /// 用于状态注册和播放查找的稳定动画标识。
        /// </summary>
        public AnimationId Id { get; }

        public AnimationClip Clip { get; }

        public bool IsReleased => _isReleased;

        public void Release()
        {
            if (_isReleased)
            {
                return;
            }

            _isReleased = true;
            var release = _release;
            _release = null;
            release?.Invoke();
        }

        public void Dispose()
        {
            Release();
        }
    }
}
