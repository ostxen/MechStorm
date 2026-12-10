using UnityEngine;

namespace ActionSequenceEditor.Views.IMGUI
{
    /// <summary>欢迎页只呈现文档意图，由所属窗口显式持有。</summary>
    public sealed class WelcomeView
    {
        /// <summary>处理欢迎页文档操作的入口。</summary>
        private readonly Presentation.SequencePresenter documents;
        /// <summary>打开偏好设置的回调。</summary>
        private readonly System.Action<Rect> showSettings;
        /// <summary>用处理欢迎页文档操作的入口和打开偏好设置的回调初始化 WelcomeView。</summary>
        public WelcomeView(Presentation.SequencePresenter documents, System.Action<Rect> showSettings)
        { this.documents = documents; this.showSettings = showSettings; }
        /// <summary>绘制当前 IMGUI 界面并处理输入。</summary>
        public void OnGUI()
        {
            var background = GUI.backgroundColor;
            try { Draw(); }
            finally { GUI.backgroundColor = background; }
        }
        /// <summary>绘制当前界面区域。</summary>
        private void Draw()
        {
            GUILayout.BeginVertical();
            GUILayout.FlexibleSpace();

            if (Styles.Logo != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                GUILayout.Label(Styles.Logo, GUILayout.Width(128), GUILayout.Height(128)); // 设置图片尺寸
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }

            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontSize = 30;
            titleStyle.fontStyle = FontStyle.Bold;
            GUILayout.Label(EditorText.Title, titleStyle);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.Space(24);

            GUI.backgroundColor = new Color(0.8f, 0.8f, 1, 1f);

            if (DrawCenteredButton(EditorText.CreateSequence))
            {
                documents.Invoke(Presentation.SequenceIntent.Create);
            }

            GUI.backgroundColor = Color.white;
            GUILayout.Space(12);
            if (DrawCenteredButton(EditorText.OpenSequence))
            {
                documents.Invoke(Presentation.SequenceIntent.Open);
            }

            GUILayout.Space(12);

            if (DrawCenteredButton(EditorText.Settings))
            {
                showSettings(new Rect(Styles.ScreenWidth - 5 - 400, 25, 400,
                    Styles.ScreenHeight - 70));
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndVertical();
        }

        /// <summary>在可用宽度中央绘制按钮。</summary>
        private bool DrawCenteredButton(string buttonText)
        {
            var ret = false;
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            var style = new GUIStyle(GUI.skin.button) { fontSize = 16, margin = new RectOffset() };
            if (GUILayout.Button(buttonText, style, GUILayout.Width(220), GUILayout.Height(44)))
            {
                ret = true;
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            return ret;
        }
    }
}