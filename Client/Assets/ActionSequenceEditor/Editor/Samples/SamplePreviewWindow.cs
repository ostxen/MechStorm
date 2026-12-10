using UnityEditor;
using UnityEngine;

namespace ActionSequenceEditor.Samples
{
    /// <summary>独立的只读预览窗口。关闭窗口只解除采样绑定，不停止时间轴播放。</summary>
    public sealed class SamplePreviewWindow : EditorWindow
    {
        /// <summary>界面的滚动位置。</summary>
        private Vector2 scroll;
        /// <summary>驱动本视图的控制器。</summary>
        private SamplePresenter presenter;
        /// <summary>保留发起工具栏的采样入口，而不是打开窗口时的快照，以便重绘时读到最新播放头。</summary>
        public void Bind(SequenceViewContext context) => presenter = new SamplePresenter(context.Capture);
        /// <summary>为指定目标打开窗口。</summary>
        public static void ShowFor(SequenceViewContext context)
        {
            var window = CreateInstance<SamplePreviewWindow>();
            window.titleContent = new GUIContent(EditorText.PreviewTitle);
            window.Bind(context); window.Show();
        }
        /// <summary>窗口停用时解除绑定并释放状态。</summary>
        private void OnDisable() => presenter = null;
        /// <summary>属性面板定时更新时刷新窗口。</summary>
        private void OnInspectorUpdate() => Repaint();

        /// <summary>绘制当前 IMGUI 界面并处理输入。</summary>
        private void OnGUI()
        {
            EditorGUILayout.HelpBox(EditorText.PreviewHint, MessageType.Info);
            var state = presenter?.Capture();
            if (state == null || !state.Available)
            {
                EditorGUILayout.LabelField(EditorText.OpenSampleFirst);
                return;
            }
            EditorGUILayout.LabelField(EditorText.Playhead, state.Time.ToString("0.00") + " / " + state.Length.ToString("0.00") + " 秒");
            var draw = GUILayoutUtility.GetRect(100, 100, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(draw, state.Background);
            for (var i = 0; i < state.Intervals.Count; i++)
            {
                var interval = state.Intervals[i];
                var x = draw.x + 15 + interval.Position * Mathf.Max(0, draw.width - 70);
                EditorGUI.DrawRect(new Rect(x, draw.y + 12 + i % 3 * 25, 35, 20), interval.Tint);
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField(EditorText.CurrentIntervals, EditorStyles.boldLabel);
            foreach (var interval in state.Intervals)
                EditorGUILayout.LabelField(interval.Caption, string.Format(EditorText.PreviewInterval, interval.Progress.ToString("P0"), interval.Offset));
            EditorGUILayout.LabelField(EditorText.CurrentLoops, EditorStyles.boldLabel);
            foreach (var loop in state.Loops)
                EditorGUILayout.LabelField(loop.Caption, string.Format(EditorText.PreviewLoop, loop.Iteration, loop.Time.ToString("0.00")));
            EditorGUILayout.LabelField(EditorText.PreviousMarkers, EditorStyles.boldLabel);
            foreach (var marker in state.Markers)
                EditorGUILayout.LabelField(marker.Time.ToString("0.00") + " 秒", marker.Message + " (#" + marker.Code + ")");
            EditorGUILayout.EndScrollView();
        }
    }
}
