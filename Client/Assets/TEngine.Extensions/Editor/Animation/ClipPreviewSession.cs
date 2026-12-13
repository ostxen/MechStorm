using System;
using TEngine.Extensions.PlayableAnimation;
using UnityEngine;

namespace TEngine.Extensions.Editor.Animation
{
    internal sealed class ClipPreviewSession : IDisposable
    {
        private readonly NativeClipPreview _preview;
        private PlayableAnimationGraph _graph;
        private AnimationMixerNode _mixer;
        private AnimationClipNode _previous;
        private AnimationClipNode _target;
        private AnimationClipNode _next;
        private int _targetIndex;
        private int _nextIndex;
        private float _lead;
        private (float Duration, AnimationFadeCurve Curve) _fade;
        private float _tail;
        private (float Duration, AnimationFadeCurve Curve) _nextFade;
        private int _stage;
        public Animator Animator => _preview.Animator;
        public Animator Source { get; }
        public AnimationClip Clip { get; }
        public float Time { get; private set; }
        public float TargetStart => _lead;
        public float TargetEnd => _target == null ? 0f : _lead + Mathf.Max(_target.Length / _target.Speed, _fade.Duration);
        public float PreviousWeight => _previous?.Weight ?? 0f;
        public float TargetWeight => _target?.Weight ?? 0f;
        public float NextWeight => _next?.Weight ?? 0f;
        public float Duration => TargetEnd + _tail;
        public bool Loop { get; set; }

        public ClipPreviewSession(Animator source, AnimationClip clip)
        {
            Source = source;
            Clip = clip;
            _preview = new NativeClipPreview(source, clip);
        }

        public void Configure(AnimationClipConfig target, AnimationId? targetId, AnimationClipConfig previous, AnimationClipConfig next,
            float lead, float tail, float? fade = null, float? nextFade = null)
        {
            _graph?.Dispose();
            _graph = null;
            _target = null;
            _previous = null;
            _next = null;
            _lead = _tail = 0f;
            Time = 0f;
            if (target == null) return;

            Loop = target.Defaults.WrapMode == WrapMode.Loop;
            _lead = previous != null ? lead : 0f;
            _fade = previous == null ? default : target.Defaults.ResolveFade(previous.Id,
                new AnimationPlaybackOptions { FadeDuration = fade });
            _nextFade = next == null ? default : next.Defaults.ResolveFade(targetId,
                new AnimationPlaybackOptions(next.Id) { FadeDuration = nextFade });
            _tail = next != null ? Mathf.Max(tail, _nextFade.Duration) : 0f;
            _graph = new PlayableAnimationGraph(Animator, "PlayableAnimation Clip Preview");
            _mixer = new AnimationMixerNode(_graph.Graph);
            _graph.SetRoot(_mixer);
            if (previous != null)
            {
                _previous = CreateNode(previous);
                _mixer.AddChild(_previous);
            }
            // The preview timeline owns its range and looping; nodes dispatch no framework events.
            _target = CreateNode(target);
            _targetIndex = _mixer.AddChild(_target);
            if (next != null)
            {
                _next = CreateNode(next);
                _nextIndex = _mixer.AddChild(_next);
            }
            Seek(0f);
        }

        private AnimationClipNode CreateNode(AnimationClipConfig transition) =>
            new AnimationClipNode(_graph.Graph, transition.Clip, transition.Defaults.WrapMode) { Speed = transition.Defaults.Speed };

        public void Seek(float time)
        {
            if (_graph == null) return;
            _mixer.Stop();
            Time = 0f;
            _stage = _previous == null ? 1 : 0;
            _mixer.CrossFade(0, 0f);
            _graph.Play();
            AdvanceTo(Mathf.Clamp(time, 0f, Duration));
        }

        public bool Tick(float delta)
        {
            if (Duration <= 0f) return false;
            var next = Time + delta;
            if (next < Duration)
            {
                AdvanceTo(next);
                return true;
            }
            if (Loop)
            {
                Seek(next % Duration);
                return true;
            }
            AdvanceTo(Duration);
            return false;
        }

        private void AdvanceTo(float time)
        {
            if (_stage == 0 && time >= TargetStart)
            {
                _mixer.Update(TargetStart - Time);
                Time = TargetStart;
                _mixer.CrossFade(_targetIndex, _fade.Duration, _fade.Curve);
                _stage = 1;
            }
            if (_stage == 1 && _next != null && time >= TargetEnd)
            {
                _mixer.Update(TargetEnd - Time);
                Time = TargetEnd;
                _mixer.CrossFade(_nextIndex, _nextFade.Duration, _nextFade.Curve);
                _stage = 2;
            }
            _mixer.Update(time - Time);
            if (_previous != null) Sample(_previous, time);
            Sample(_target, time - TargetStart);
            if (_next != null) Sample(_next, time - TargetEnd);
            // Explicit time sampling works with Unity's manual graph in Edit Mode as well as when scrubbing.
            _graph.Graph.Evaluate(0f);
            Time = time;
        }

        private static void Sample(AnimationClipNode node, float elapsed)
        {
            float local = Mathf.Max(0f, elapsed) * node.Speed;
            node.Time = node.WrapMode == WrapMode.Once ? Mathf.Min(local, Mathf.Max(0f, node.Length - .0001f)) : local;
        }

        public void Draw(Rect rect, bool showGrid) => _preview.Draw(rect, Time, Mathf.Max(Duration, 0.0001f), showGrid);

        public void ResetView() => _preview.ResetView();

        public void Dispose()
        {
            _graph?.Dispose();
            _graph = null;
            _preview.Dispose();
        }
    }
}
