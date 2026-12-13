using System;
using TEngine.Extensions.PlayableAnimation;
using UnityEngine;

namespace MechStorm.Runtime
{
    /// <summary>同步一台机兵的移动、持械姿势和全身动作。</summary>
    internal sealed class MechAnimationDriver
    {
        /// <summary>当前模型的播放控制器。</summary>
        private readonly PlayableAnimationController _player;
        /// <summary>全身动作期间只静音，不丢弃持械姿势。</summary>
        private readonly AnimationLayer _upperBody;
        /// <summary>用于将移动速度换算为世界距离的格宽。</summary>
        private readonly float _cellSize;
        /// <summary>本段移动已经结算的目标格心。</summary>
        private Vector3 _destination;
        /// <summary>非零时表示正在移向目标格心。</summary>
        private float _speed;
        /// <summary>正在播放的一次性动作，包括保持终态的死亡动作。</summary>
        private AnimationStateHandle _fullBodyAction;
        /// <summary>只等待尚未抵达的移动与一次性动作，不等待循环待机。</summary>
        public bool IsPresenting => _speed > 0f || _fullBodyAction != null;
        /// <summary>死亡后不再恢复持械状态。</summary>
        private bool _dead;

        /// <summary>公共动作在底层，当前武器的待机在上身层。</summary>
        public MechAnimationDriver(PlayableAnimationController player, AnimationClipLibrary common, AnimationId stanceId, AnimationClipLibrary stance, AvatarMask mask, float cellSize)
        {
            _player = player;
            _cellSize = cellSize;
            player.BindLibrary(common);
            if (!stance.TryGet(stanceId, out var entry)) throw new InvalidOperationException($"{stance.name} 缺少 {stanceId}");
            if (entry.Defaults.WrapMode != WrapMode.Loop)
                throw new InvalidOperationException($"{stanceId} 必须为循环姿势。");
            player.AddClip(entry);
            _upperBody = player.Layers[1];
            _upperBody.Mask = mask;
            _upperBody.Weight = 1f;
            _upperBody.Play(stanceId, 0f);
            player.Play(Animations.Common.Idle, 0f);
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
            _fullBodyAction = null;
            _upperBody.Weight = 1f;
            _player.Play(run ? Animations.Common.Run : Animations.Common.Walk);
        }

        /// <summary>播放武器攻击时让持械覆盖层让位。</summary>
        public AnimationStateHandle PlayAttack(AnimationClipLibrary library, AnimationId id, AnimationEventMarker hit)
        {
            if (!_player.HasClip(id))
            {
                if (!library.TryGet(id, out var entry)) throw new InvalidOperationException($"{library.name} 缺少 {id}");
                if (entry.Defaults.WrapMode != WrapMode.Once || entry.Clip == null || entry.Clip.length <= 0f)
                    throw new InvalidOperationException($"{id} 必须为可完成的单次攻击。");
                _player.AddClip(entry);
                // 同一动作会复用状态，标记只随片段注册一次。
                if (hit != null) _player.GetState(id).AddMarker(hit);
            }
            FullBody(id);
            return _fullBodyAction;
        }

        /// <summary>所有武器共用受击和死亡，死亡后保留最后姿势。</summary>
        public void PlayImpact(bool lethal)
        {
            _dead = lethal;
            FullBody(lethal ? Animations.Common.Death : Animations.Common.Hit);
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
            else if (_fullBodyAction is { IsComplete: true })
            {
                _fullBodyAction = null;
                if (!_dead) Idle();
            }
        }

        /// <summary>打断移动时先同步到权威格心，再从头播放一次全身动作。</summary>
        private void FullBody(AnimationId id)
        {
            if (_speed > 0f) { _player.transform.position = _destination; _speed = 0f; }
            _upperBody.Weight = 0f;
            _player.Play(id);
            _fullBodyAction = _player.GetState(id);
        }

        /// <summary>恢复底层待机和上半身持械。</summary>
        private void Idle()
        {
            _player.Play(Animations.Common.Idle);
            _upperBody.Weight = 1f;
        }
    }
}
