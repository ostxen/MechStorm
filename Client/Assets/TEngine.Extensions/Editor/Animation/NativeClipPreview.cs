using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TEngine.Extensions.Editor.Animation
{
    // Unity 2022.3 has no public API for hosting the Inspector's animation viewport
    // independently of its clip inspector. Keep that version-sensitive binding here.
    internal sealed class NativeClipPreview : IDisposable
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly Type PreviewType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.AvatarPreview", true);
        private static readonly Type SelectionType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.AvatarPreviewSelection", true);
        private static readonly ConstructorInfo Constructor = PreviewType.GetConstructor(new[] { typeof(Animator), typeof(Motion) });
        private static readonly MethodInfo GetSelection = SelectionType.GetMethod("GetPreview");
        private static readonly MethodInfo SetSelection = SelectionType.GetMethod("SetPreview");
        private static readonly FieldInfo FloorPlane = Field("m_FloorPlane");
        private static readonly FieldInfo Direction = Field("m_PreviewDir");
        private static readonly FieldInfo Zoom = Field("m_ZoomFactor");
        private static readonly FieldInfo AvatarScale = Field("m_AvatarScale");
        private static readonly FieldInfo Previewables = Field("m_Previewables");
        private static readonly FieldInfo TimeControl = Field("timeControl");
        private static readonly FieldInfo CurrentTime = TimeControl.FieldType.GetField("currentTime");
        private static readonly FieldInfo StopTime = TimeControl.FieldType.GetField("stopTime");
        private static readonly FieldInfo[] Materials = { Field("m_FloorMaterial"), Field("m_FloorMaterialSmall"),
            Field("m_ShadowMaskMaterial"), Field("m_ShadowPlaneMaterial") };
        private static readonly PropertyInfo Cursor = PreviewType.GetProperty("currentCursor", Instance);
        private static readonly PropertyInfo Utility = PreviewType.GetProperty("previewUtility", Instance);
        private static readonly int ViewHint = "TEngine.NativeClipViewport".GetHashCode();

        private readonly object _preview;
        private readonly object _time;
        private readonly Action<Rect, GUIStyle> _render;
        private readonly Action<Event, EventType, int, Rect> _handleView;
        private readonly Action<Event, EventType, Rect> _frame;
        private readonly Action _focus;
        private readonly Action _cleanup;
        private readonly Vector2 _initialDirection;
        private readonly Mesh _hiddenFloor;
        private int _viewId;
        private bool _focusOnPose = true;

        public Animator Animator { get; }

        public NativeClipPreview(Animator source, AnimationClip clip)
        {
            // The native constructor prefers Unity's shared preview selection over the
            // supplied animator. Scope the override to construction and restore it immediately.
            var animationType = clip == null ? ModelImporterAnimationType.None :
                clip.humanMotion ? ModelImporterAnimationType.Human : ModelImporterAnimationType.Generic;
            var selection = GetSelection.Invoke(null, new object[] { animationType });
            SetSelection.Invoke(null, new object[] { animationType, source.gameObject });
            try { _preview = Constructor.Invoke(new object[] { source, clip }); }
            finally { SetSelection.Invoke(null, new[] { (object)animationType, selection }); }

            _cleanup = Bind<Action>("OnDisable");
            try
            {
                Bind<Action>("Init")();
                _render = Bind<Action<Rect, GUIStyle>>("DoRenderPreview");
                _handleView = Bind<Action<Event, EventType, int, Rect>>("HandleViewTool");
                _frame = Bind<Action<Event, EventType, Rect>>("DoAvatarPreviewFrame");
                _focus = Bind<Action>("ResetPreviewFocus");
                _time = TimeControl.GetValue(_preview);
                _initialDirection = (Vector2)Direction.GetValue(_preview);
                Animator = (Animator)PreviewType.GetProperty("Animator", Instance).GetValue(_preview);
                var model = (GameObject)PreviewType.GetProperty("PreviewObject", Instance).GetValue(_preview);
                if (Animator == null) throw new InvalidOperationException("Unity did not create an Animator for the selected preview model.");
                foreach (var behaviour in model.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.enabled = false;
                // AvatarPreview invokes this optional callback even for disabled components.
                Previewables.SetValue(_preview, Array.CreateInstance(Previewables.FieldType.GetElementType(), 0));
                foreach (var animator in model.GetComponentsInChildren<Animator>(true)) animator.enabled = animator == Animator;
                Animator.runtimeAnimatorController = null;
                Animator.applyRootMotion = false;
                Animator.fireEvents = false;
                Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                // A valid but degenerate submesh lets the native renderer keep its normal
                // pass ordering when the tool's optional grid switch is off.
                _hiddenFloor = new Mesh { name = "Hidden Preview Floor", hideFlags = HideFlags.HideAndDontSave,
                    vertices = new[] { Vector3.zero }, triangles = new[] { 0, 0, 0 } };
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Draw(Rect rect, float time, float duration, bool showGrid)
        {
            var evt = Event.current;
            _viewId = GUIUtility.GetControlID(ViewHint, FocusType.Passive, rect);
            if (evt.type == EventType.Repaint)
            {
                if (_focusOnPose)
                {
                    _focus();
                    _focusOnPose = false;
                }
                CurrentTime.SetValue(_time, time);
                StopTime.SetValue(_time, duration);
                var floor = FloorPlane.GetValue(_preview);
                if (!showGrid) FloorPlane.SetValue(_preview, _hiddenFloor);
                var utility = (PreviewRenderUtility)Utility.GetValue(_preview);
                try { _render(rect, "preBackground"); }
                finally
                {
                    FloorPlane.SetValue(_preview, floor);
                    utility.EndAndDrawPreview(rect);
                }
            }

            var type = evt.GetTypeForControl(_viewId);
            if (!rect.Contains(evt.mousePosition) && GUIUtility.hotControl != _viewId) return;
            if (type != EventType.ScrollWheel || rect.Contains(evt.mousePosition))
                _handleView(evt, type, _viewId, rect);
            _frame(evt, type, rect);
            if (evt.type == EventType.Repaint) EditorGUIUtility.AddCursorRect(rect, (MouseCursor)Cursor.GetValue(_preview));
        }

        public void ResetView()
        {
            Direction.SetValue(_preview, _initialDirection);
            Zoom.SetValue(_preview, AvatarScale.GetValue(_preview));
            _focusOnPose = true;
        }

        public void Dispose()
        {
            if (_viewId != 0 && GUIUtility.hotControl == _viewId)
            {
                EditorGUIUtility.SetWantsMouseJumping(0);
                GUIUtility.hotControl = 0;
            }
            _cleanup();
            foreach (var field in Materials) Object.DestroyImmediate((Material)field.GetValue(_preview));
            Object.DestroyImmediate(_hiddenFloor);
        }

        private static FieldInfo Field(string name) => PreviewType.GetField(name, Instance);
        private T Bind<T>(string name) where T : Delegate => (T)PreviewType.GetMethod(name, Instance).CreateDelegate(typeof(T), _preview);
    }
}
