using System;
using ActionSequenceEditor;
using ActionSequenceEditor.AnimationPreview;
using ActionSequenceEditor.Presentation;
using MechStorm.Presentation.Actions;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace MechStorm.ActionSequence.Editor
{
    /// <summary>IMGUI 的机兵预览入口。</summary>
    [IMGUIToolBarFor(typeof(MechActionSequence))]
    public sealed class MechImguiToolBar : IMGUIToolBar
    {
        /// <summary>绑定当前序列窗口的播放头。</summary>
        public override void OnGUI(SequenceViewContext context)
        {
            if (GUILayout.Button("机兵预览", EditorStyles.toolbarButton, GUILayout.MinWidth(74))) MechActionPreviewWindow.ShowFor(context);
        }
    }

    /// <summary>UI Toolkit 的机兵预览入口。</summary>
    [ToolKitBarFor(typeof(MechActionSequence))]
    public sealed class MechToolkitToolBar : UIToolKitBar
    {
        /// <summary>使用原生工具栏按钮。</summary>
        public override VisualElement CreateGUI(SequenceViewContext context)
            => new ToolbarButton(() => MechActionPreviewWindow.ShowFor(context)) { text = "机兵预览", style = { paddingLeft = 10, paddingRight = 10 } };
    }

    /// <summary>仅采样共享时间轴；停靠窗口没有独立播放状态。</summary>
    public sealed class MechActionPreviewWindow : AnimationPreviewWindow
    {
        /// <summary>命中列表滚动位置。</summary>
        private Vector2 _scroll;
        private static readonly string[] Models = { "MechUnit_01", "MechUnit_02", "MechUnit_03", "MechUnit_04" };
        private static readonly string[] Outfits = { "自动", "无配装", "DualSword", "MachineGun", "Shotgun", "Sniper" };
        private int _model, _outfit;

        /// <summary>两个工具栏共用同一停靠窗口。</summary>
        public static void ShowFor(SequenceViewContext context)
        {
            var window = GetWindow<MechActionPreviewWindow>("机兵预览");
            window.Bind(context);
        }

        /// <summary>重新绑定时不复用上一文档的视口。</summary>
        public void Bind(SequenceViewContext context)
        {
            BindSource(context, MechActionPreview.ActiveClip, node => MechAnimationCatalog.Current.Resolve(Key(node)));
        }

        private static string Key(SequenceNodeSnapshot node) => node.Field<string>(nameof(MechAnimationClip.AnimationKey), string.Empty);
        protected override string Caption(SequenceNodeSnapshot node, AnimationClip clip) => Key(node);
        protected override void Assemble(Animator copy, SequenceNodeSnapshot node) => MechActionPreview.Assemble(copy, Key(node), Outfits[_outfit]);

        protected override GameObject DrawModelPicker()
        {
            _model = EditorGUILayout.Popup(_model, Models, EditorStyles.toolbarPopup, GUILayout.MinWidth(88));
            GUILayout.Label("配装", GUILayout.Width(30));
            _outfit = EditorGUILayout.Popup(_outfit, Outfits, EditorStyles.toolbarPopup, GUILayout.MinWidth(60));
            return MechActionPreview.Model(Models[_model]);
        }

        protected override void DrawFooter(SequenceViewSnapshot state, SequenceNodeSnapshot clip, FrameGrid grid)
        {
            if (GUILayout.Button("在当前帧添加命中", EditorStyles.toolbarButton))
            {
                var reason = Context.AddPoint<MechEventTrack, HitMarker>(grid.TimeAt(grid.FrameAt(state.Time)));
                if (reason != null) ShowNotification(new GUIContent(reason));
            }
            if (!System.Linq.Enumerable.Any(state.Clips, n => n.Type == typeof(HitMarker))) return;
            using var scroll = new EditorGUILayout.ScrollViewScope(_scroll, GUILayout.Height(64));
            _scroll = scroll.scrollPosition;
            foreach (var hit in state.Clips)
            {
                if (hit.Type != typeof(HitMarker)) continue;
                var label = $"定位 Hit   {hit.Start:F6} s";
                if (hit.Start >= clip.Start && hit.Start <= clip.End)
                {
                    var index = grid.FrameAt(hit.Start);
                    label += $"   第 {index} 帧";
                    if (!Mathf.Approximately(hit.Start, grid.TimeAt(index))) label += "（未对齐）";
                }
                if (GUILayout.Button(label)) Context.Seek(hit.Start);
            }
        }
    }
}
