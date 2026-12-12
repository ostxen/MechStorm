using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace ActionSequenceEditor.AnimationPreview
{
    /// <summary>隔离的单模型视口。时间只由外部播放头提供。</summary>
    public sealed class AnimationPreviewStage : IDisposable
    {
        /// <summary>持有场景、预览副本、灯光和相机。</summary>
        private readonly PreviewRenderUtility _utility;
        /// <summary>手动采样图，不随编辑器时钟推进。</summary>
        private PlayableGraph _graph;
        /// <summary>当前源动作。</summary>
        private readonly AnimationClipPlayable _motion;
        /// <summary>只允许业务装配预览副本。</summary>
        public Animator Animator { get; }
        /// <summary>用于判定是否切换了源资源。</summary>
        public AnimationClip Clip { get; }
        /// <summary>用户选择的模型资源。</summary>
        public GameObject Model { get; }
        /// <summary>初次构图的模型包围盒。</summary>
        private Bounds _bounds;
        /// <summary>场景网格的线材质。</summary>
        private Material _gridMaterial;
        /// <summary>场景网格的线段。</summary>
        private Mesh _grid;
        /// <summary>旋转拖动使用独立的 IMGUI 捕获。</summary>
        private int _drag;

        /// <summary>仅从项目资源创建副本，不采样当前场景对象。</summary>
        public AnimationPreviewStage(GameObject model, AnimationClip clip, Action<Animator> assemble = null)
        {
            if (!model || !EditorUtility.IsPersistent(model) || !model.GetComponentInChildren<Animator>(true))
                throw new InvalidOperationException("请选择包含 Animator 的模型预制体。");
            if (!clip || clip.legacy || clip.frameRate <= 0) throw new InvalidOperationException("请选择有效的非 Legacy 动画。");
            Model = model;
            Clip = clip;
            _utility = new PreviewRenderUtility();
            try
            {
                var root = _utility.InstantiatePrefabInScene(model);
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Animator = root.GetComponentInChildren<Animator>(true);
                if (clip.humanMotion && !Animator.isHuman) throw new InvalidOperationException("人形动画需要有效的人形 Avatar。");
                Animator.runtimeAnimatorController = null;
                Animator.applyRootMotion = false;
                Animator.fireEvents = false;
                Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                assemble?.Invoke(Animator);
                foreach (var script in root.GetComponentsInChildren<MonoBehaviour>(true)) if (script) script.enabled = false;
                foreach (var animator in root.GetComponentsInChildren<Animator>(true)) animator.enabled = animator == Animator;
                root.SetActive(true);
                _graph = PlayableGraph.Create("Sequence preview");
                _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                _motion = AnimationClipPlayable.Create(_graph, clip);
                AnimationPlayableOutput.Create(_graph, "Pose", Animator).SetSourcePlayable(_motion);
                _graph.Play();
                Seek(0);
                var renderers = root.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) throw new InvalidOperationException("预览模型没有可见的渲染器。");
                _bounds = renderers[0].bounds;
                foreach (var renderer in renderers) _bounds.Encapsulate(renderer.bounds);
                _utility.camera.fieldOfView = 32;
                _utility.camera.clearFlags = CameraClearFlags.SolidColor;
                _utility.camera.backgroundColor = new Color(.18f, .19f, .21f);
                _utility.ambientColor = new Color(.45f, .45f, .45f);
                _utility.lights[0].intensity = 1.2f;
                _utility.lights[0].transform.rotation = Quaternion.Euler(40, 150, 0);
                _utility.lights[1].intensity = .8f;
                _utility.lights[1].transform.rotation = Quaternion.Euler(25, -40, 0);
            }
            catch { Dispose(); throw; }
        }

        /// <summary>循环源的末端取最后姿势，不能跳回起点。</summary>
        public void Seek(float time)
        {
            _motion.SetTime(Mathf.Clamp(time, 0, Mathf.Max(0, Clip.length - .0001f)));
            _graph.Evaluate(0);
        }

        /// <summary>使用相机专属网格，不向用户场景添加物体。</summary>
        private void DrawGrid(Camera camera, float radius)
        {
            if (!_grid)
            {
                const int count = 40;
                var vertices = new Vector3[(2 * count + 1) * 4];
                var indices = new int[vertices.Length];
                var size = radius * 8;
                for (var i = -count; i <= count; ++i)
                {
                    var j = (i + count) * 4;
                    var p = i * size / count;
                    vertices[j] = new Vector3(-size, 0, p); vertices[j + 1] = new Vector3(size, 0, p);
                    vertices[j + 2] = new Vector3(p, 0, -size); vertices[j + 3] = new Vector3(p, 0, size);
                }
                for (var i = 0; i < indices.Length; i++) indices[i] = i;
                _grid = new Mesh { hideFlags = HideFlags.HideAndDontSave, vertices = vertices };
                _grid.SetIndices(indices, MeshTopology.Lines, 0);
                _gridMaterial = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
                _gridMaterial.SetColor("_Color", new Color(.34f, .35f, .37f));
            }
            Graphics.DrawMesh(_grid, Matrix4x4.identity, _gridMaterial, 0, camera);
        }

        /// <summary>视角归窗口所有，跨动作切换时保持相同观察方向。</summary>
        internal void Draw(Rect rect, ref Vector3 view, bool grid)
        {
            var e = Event.current;
            var id = GUIUtility.GetControlID(FocusType.Passive, rect);
            if (rect.Contains(e.mousePosition) && e.type == EventType.MouseDown && e.button == 0)
            {
                _drag = GUIUtility.hotControl = id;
                e.Use();
            }
            if (_drag == id && GUIUtility.hotControl == id)
            {
                if (e.type == EventType.MouseDrag)
                {
                    view.y += e.delta.x * .5f;
                    view.x = Mathf.Clamp(view.x - e.delta.y * .5f, -85, 85);
                    GUI.changed = true; e.Use();
                }
                if (e.rawType == EventType.MouseUp) { _drag = GUIUtility.hotControl = 0; e.Use(); }
            }
            if (rect.Contains(e.mousePosition) && e.type == EventType.ScrollWheel)
            {
                view.z = Mathf.Clamp(view.z * Mathf.Exp(e.delta.y * .06f), .15f, 6);
                GUI.changed = true; e.Use();
            }
            if (e.type != EventType.Repaint || rect.width < 2 || rect.height < 2) return;
            var camera = _utility.camera;
            var radius = Mathf.Max(.05f, _bounds.extents.magnitude);
            var distance = radius * 3.8f * view.z * Mathf.Max(1, rect.height / rect.width);
            camera.transform.rotation = Quaternion.Euler(view.x, view.y, 0);
            camera.transform.position = _bounds.center - camera.transform.forward * distance;
            camera.nearClipPlane = radius * .01f;
            camera.farClipPlane = distance + radius * 16;
            _utility.BeginPreview(rect, GUIStyle.none);
            try
            {
                if (grid) DrawGrid(camera, radius);
                _utility.Render(true);
            }
            finally { _utility.EndAndDrawPreview(rect); }
        }

        /// <summary>先断开动画输出，再销毁预览场景。</summary>
        public void Dispose()
        {
            if (_drag != 0 && GUIUtility.hotControl == _drag) GUIUtility.hotControl = 0;
            if (_graph.IsValid()) _graph.Destroy();
            UnityEngine.Object.DestroyImmediate(_grid);
            UnityEngine.Object.DestroyImmediate(_gridMaterial);
            _utility.Cleanup();
        }
    }
}
