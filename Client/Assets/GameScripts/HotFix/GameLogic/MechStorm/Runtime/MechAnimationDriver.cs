using System;
using TEngine.Extensions.SimpleAnimation;
using UnityEngine;

namespace MechStorm.Runtime
{
    /// <summary>同步一台机兵的移动、持械姿势和全身动作。</summary>
    internal sealed class MechAnimationDriver
    {
        /// <summary>当前模型的播放控制器。</summary>
        private readonly PlayableAnimationController _player;
        /// <summary>用于将移动速度换算为世界距离的格宽。</summary>
        private readonly float _cellSize;
        /// <summary>本段移动已经结算的目标格心。</summary>
        private Vector3 _destination;
        /// <summary>非零时表示正在移向目标格心。</summary>
        private float _speed;
        /// <summary>完成后恢复待机的全身动作。</summary>
        private AnimationStateHandle _recover;
        /// <summary>死亡后不再恢复持械状态。</summary>
        private bool _dead;

        /// <summary>公共动作在底层，当前武器的待机在上身层。</summary>
        public MechAnimationDriver(PlayableAnimationController player, AnimationClipLibrary common, string stanceKey, AnimationClipLibrary stance, AvatarMask mask, float cellSize)
        {
            _player = player;
            _cellSize = cellSize;
            player.BindLibrary(common);
            if (!stance.TryGet(stanceKey, out var entry)) throw new InvalidOperationException($"{stance.name} 缺少 {stanceKey}");
            player.AddClip(stanceKey, entry.Clip, 1, WrapMode.Loop);
            player.SetLayerMask(1, mask);
            player.SetLayerWeight(1, 1f);
            player.Play(stanceKey, 0f);
            player.Play("Common.Idle", 0f);
        }

        /// <summary>播放短距离行走或长距离快速移动；撤销位置直接对齐。</summary>
        public void MoveTo(Vector3 position, bool animate)
        {
            var root = _player.transform;
            _destination = position;
            var delta = position - root.position;
            if (!animate || _dead || delta.sqrMagnitude < 0.000001f)
            {
                root.position = position;
                if (_speed > 0f) Idle();
                _speed = 0f;
                return;
            }
            bool run = delta.magnitude > _cellSize * 1.5f;
            root.rotation = Quaternion.LookRotation(delta);
            _speed = _cellSize * (run ? 4f : 2f);
            _recover = null;
            _player.SetLayerWeight(1, 1f);
            _player.Play(run ? "Common.Run" : "Common.Walk");
        }

        /// <summary>播放武器攻击时让持械覆盖层让位。</summary>
        public void PlayAttack(AnimationClipLibrary library, string key)
        {
            if (!_player.TryGetState(key, out _))
            {
                if (!library.TryGet(key, out var entry)) throw new InvalidOperationException($"{library.name} 缺少 {key}");
                _player.AddClip(key, entry.Clip, 0, WrapMode.Once);
            }
            FullBody(key);
        }

        /// <summary>所有武器共用受击和死亡，死亡后保留最后姿势。</summary>
        public void PlayImpact(bool lethal)
        {
            _dead = lethal;
            FullBody(lethal ? "Common.Death" : "Common.Hit");
            if (lethal) _recover = null;
        }

        /// <summary>按帧推进模型到格心并处理动作自然结束。</summary>
        public void TickAnimation(float dt)
        {
            if (_speed > 0f)
            {
                var root = _player.transform;
                root.position = Vector3.MoveTowards(root.position, _destination, _speed * dt);
                if (root.position == _destination) { _speed = 0f; Idle(); }
            }
            else if (_recover != null && _recover.IsComplete) Idle();
        }

        /// <summary>打断移动时先同步到权威格心，再从头播放一次全身动作。</summary>
        private void FullBody(string key)
        {
            if (_speed > 0f) { _player.transform.position = _destination; _speed = 0f; }
            _player.SetLayerWeight(1, 0f);
            _player.Play(new AnimationPlaybackOptions(key) { WrapMode = WrapMode.Once });
            _recover = _player.GetState(key);
        }

        /// <summary>恢复底层待机和上半身持械。</summary>
        private void Idle()
        {
            _recover = null;
            _player.Play("Common.Idle");
            _player.SetLayerWeight(1, 1f);
        }
    }
}
