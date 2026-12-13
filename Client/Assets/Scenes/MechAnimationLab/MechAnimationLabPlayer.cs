using TEngine.Extensions.PlayableAnimation;
using UnityEngine;

namespace MechStorm.AnimationLab
{
    [RequireComponent(typeof(PlayableAnimationController))]
    public sealed class MechAnimationLabPlayer : MonoBehaviour
    {
        public static readonly AnimationId EmptyIdle = new("Idle.Empty");
        public static readonly AnimationId ArmedIdle = new("Idle.Armed");
        public static readonly AnimationId ArmedWalk = new("Walk.Armed");
        public static readonly AnimationId Shot = new("Shoot");
        public static readonly AnimationId ArmedBlend = new("Armed.Blend");

        private PlayableAnimationController _player;
        private AnimationId? _returnAfterShot;

        private void OnEnable()
        {
            _player = GetComponent<PlayableAnimationController>();
            _player.Initialize();
            _player.RegisterBlendTree(ArmedBlend, new AnimationBlendTree1DDefinition(new[]
            {
                new AnimationBlendTreeSample1D(ArmedIdle, 0f),
                new AnimationBlendTreeSample1D(ArmedWalk, 1f)
            }));
            _player.EventQueue.Completed += OnCompleted;
            SelectLoop(EmptyIdle);
        }

        private void OnDisable()
        {
            _player.EventQueue.Completed -= OnCompleted;
            _returnAfterShot = null;
        }

        public void SelectLoop(AnimationId key)
        {
            _returnAfterShot = null;
            if (key == ArmedBlend) _player.Play(key, .1f);
            else _player.Play(key);
        }

        public void SetArmedBlend(float value)
        {
            _player.SetBlendTreeParameter(ArmedBlend, value);
            if (_player.Layers[0].CurrentId != ArmedBlend)
                SelectLoop(ArmedBlend);
        }

        public void Shoot()
        {
            var current = _player.Layers[0].CurrentId;
            if (current == null || current == Shot || current == EmptyIdle)
                return;

            _returnAfterShot = current;
            _player.Play(Shot);
        }

        private void OnCompleted(AnimationStateHandle state)
        {
            if (state.Id == Shot && _returnAfterShot != null)
                SelectLoop(_returnAfterShot.Value);
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(12f, 12f, 196f, 235f), GUI.skin.box);
            var key = _player.Layers[0].CurrentId;
            GUILayout.Label($"Playable: {key}");
            if (GUILayout.Button("Empty idle")) SelectLoop(EmptyIdle);
            if (GUILayout.Button("Armed idle")) SelectLoop(ArmedIdle);
            if (GUILayout.Button("Armed walk (in place)")) SelectLoop(ArmedWalk);
            var enabled = GUI.enabled;
            GUI.enabled = enabled && key != Shot && key != EmptyIdle;
            if (GUILayout.Button("Shoot once")) Shoot();
            GUI.enabled = enabled;
            GUILayout.Label("One-dimensional blend");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("0%")) SetArmedBlend(0f);
            if (GUILayout.Button("50%")) SetArmedBlend(0.5f);
            if (GUILayout.Button("100%")) SetArmedBlend(1f);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
