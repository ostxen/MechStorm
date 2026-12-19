using MechStorm.Presentation.Config;
using System.Collections.Generic;
using MechStorm.Presentation.Board;
using UnityEditor;
using UnityEngine;
using Cell = MechStorm.Battle.Foundation.Vector2Int;
using Kind = MechStorm.Presentation.Board.BattleCellHighlightType;

namespace MechStorm.Editor
{
    [CustomEditor(typeof(BattleGridOverlayStyle))]
    public sealed class BattleGridOverlayStyleEditor : UnityEditor.Editor
    {
        private static readonly string[] Modes = { "行动", "指令" };
        private static readonly Cell[] MoveCells = { new(0,1), new(1,1), new(2,1), new(3,1), new(0,2), new(1,2), new(3,2), new(1,3) };
        private static readonly Dictionary<Cell, Kind> Action = new()
        {
            [new(1,1)] = Kind.MoveAndAttack, [new(2,1)] = Kind.MoveAndAttack,
            [new(2,2)] = Kind.Attack, [new(3,2)] = Kind.ValidTarget, [new(3,3)] = Kind.Attack
        };
        private static readonly Dictionary<Cell, Kind> Command = new()
        {
            [new(0,1)] = Kind.Ability, [new(1,1)] = Kind.Ability,
            [new(0,2)] = Kind.Ability, [new(1,2)] = Kind.ValidAbilityTarget,
            [new(3,2)] = Kind.SelectedAbilityTarget
        };
        private PreviewRenderUtility _preview;
        private BattleRangeHighlighter _range;
        private Material _material;
        private int _mode;
        private bool _dirty = true;
        private BattleGridOverlayStyle Style => (BattleGridOverlayStyle)target;

        private void OnEnable() => Undo.undoRedoPerformed += Refresh;
        private void Refresh() { _dirty = true; Repaint(); }
        private void OnDisable()
        {
            Undo.undoRedoPerformed -= Refresh;
            _range?.Dispose();
            _range = null;
            _preview?.Cleanup();
            _preview = null;
            if (_material) DestroyImmediate(_material);
        }

        public override void OnInspectorGUI()
        {
            if (DrawDefaultInspector()) Refresh();
            EditorGUILayout.LabelField("相邻短线净距", $"{Style.NeighborGapPercent:0.##}% 格宽");
            if (Style.GeometryError is string error)
            {
                EditorGUILayout.HelpBox(error, MessageType.Warning);
                return;
            }
            var mode = GUILayout.Toolbar(_mode, Modes);
            if (mode != _mode) { _mode = mode; Refresh(); }
            var rect = GUILayoutUtility.GetRect(100, 210, GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint) return;
            UpdateSample();
            _preview.BeginPreview(rect, GUIStyle.none);
            _preview.camera.orthographicSize = Mathf.Max(2.0f, 2.45f * rect.height / Mathf.Max(1, rect.width));
            _preview.camera.Render();
            _preview.EndAndDrawPreview(rect);
        }

        private void UpdateSample()
        {
            EnsurePreview();
            if (!_dirty) return;
            _range.Show(_mode == 0 ? Action : Command, _mode == 0 ? MoveCells : null);
            _dirty = false;
        }

        private void EnsurePreview()
        {
            if (_preview != null) return;
            _preview = new PreviewRenderUtility();
            var camera = _preview.camera;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.19f, .21f, .24f);
            camera.orthographic = true;
            camera.transform.rotation = Quaternion.Euler(65, 0, 0);
            camera.transform.position = new Vector3(2, 0, 2.3f) - camera.transform.forward * 8;
            _material = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
            _range = new BattleRangeHighlighter(4, 4, new GridCoordinateConverter(), _material, Style, camera.gameObject.scene);
        }
    }
}
