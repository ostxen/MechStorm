using System;
using UnityEditor;
using UnityEngine;

namespace ActionSequenceEditor.Views.IMGUI
{
    /// <summary>处理选择器预览区的原生尺寸拖动与折叠偏好。</summary>
    [Serializable]
    internal class PreviewResizer
    {
        /// <summary>拖动时暂存的预览尺寸。</summary>
        private static float s_DraggedPreviewSize;
        /// <summary>本帧显示的预览高度。</summary>
        private static float s_CurrentPreviewHeight;
        /// <summary>开始拖动手柄时的纵坐标。</summary>
        private static float s_MouseDownY;
        /// <summary>开始拖动前的预览尺寸。</summary>
        private static float s_ValueAtMouseDown;
        /// <summary>指针是否已拖动手柄。</summary>
        private static bool s_MouseDragged;
        /// <summary>最近读取的预览尺寸偏好。</summary>
        [SerializeField] private float m_CachedPref;
        /// <summary>用于分配拖动手柄控件标识的哈希。</summary>
        [SerializeField] private int m_ControlHash;
        /// <summary>保存预览尺寸时使用的偏好键。</summary>
        [SerializeField] private string m_PrefName;
        /// <summary>本次绘制使用的控件标识。</summary>
        private int _controlId;

        /// <summary>接收手柄输入的控件标识。</summary>
        private int ControlId
        {
            get
            {
                if (_controlId == 0)
                {
                    _controlId = GUIUtility.GetControlID(m_ControlHash, FocusType.Passive, default(Rect));
                }

                return _controlId;
            }
        }

        /// <summary>初始化此对象所需的状态。</summary>
        public void Init(string prefName)
        {
            if (m_ControlHash != 0 && !string.IsNullOrEmpty(m_PrefName))
            {
                return;
            }

            m_ControlHash = prefName.GetHashCode();
            m_PrefName = "Preview_" + prefName;
            m_CachedPref = EditorPrefs.GetFloat(m_PrefName, 1f);
        }

        /// <summary>处理预览区边缘的拖动。</summary>
        public float ResizeHandle(Rect windowRect, float minimumPreviewHeight, float minimumContentHeight, float handleHeight)
        {
            return ResizeHandle(windowRect, minimumPreviewHeight, minimumContentHeight, handleHeight, default(Rect));
        }

        /// <summary>处理预览区边缘的拖动。</summary>
        public float ResizeHandle(Rect windowRect, float minimumPreviewHeight, float minimumContentHeight, float handleHeight,
            Rect horizontalDragBounds)
        {
            if (Mathf.Abs(m_CachedPref) < minimumPreviewHeight)
            {
                m_CachedPref = minimumPreviewHeight * Mathf.Sign(m_CachedPref);
            }

            float maximumPreviewHeight = windowRect.height - minimumContentHeight;
            bool isDragging = GUIUtility.hotControl == ControlId;
            float previewHeight = (!isDragging) ? Mathf.Max(0f, m_CachedPref) : s_DraggedPreviewSize;
            bool expanded = m_CachedPref > 0f;
            float rememberedExpandedHeight = Mathf.Abs(m_CachedPref);
            Rect handleRect = new Rect(0f, windowRect.height - previewHeight - handleHeight, windowRect.width,
                handleHeight);
            if (horizontalDragBounds.width != 0f)
            {
                handleRect.x = horizontalDragBounds.x;
                handleRect.width = horizontalDragBounds.width;
            }

            bool wasExpanded = expanded;
            previewHeight = -PixelPreciseCollapsibleSlider(ControlId, handleRect, -previewHeight, -maximumPreviewHeight, 0f, ref expanded);
            previewHeight = Mathf.Min(previewHeight, maximumPreviewHeight);
            isDragging = (GUIUtility.hotControl == ControlId);
            if (isDragging)
            {
                s_DraggedPreviewSize = previewHeight;
            }

            if (previewHeight < minimumPreviewHeight)
            {
                previewHeight = ((previewHeight >= minimumPreviewHeight * 0.5f) ? minimumPreviewHeight : 0f);
            }

            if (expanded != wasExpanded)
            {
                previewHeight = ((!expanded) ? 0f : rememberedExpandedHeight);
            }

            expanded = (previewHeight >= minimumPreviewHeight / 2f);
            if (GUIUtility.hotControl == 0)
            {
                if (previewHeight > 0f)
                {
                    rememberedExpandedHeight = previewHeight;
                }

                float signedPreviewHeight = rememberedExpandedHeight * (float)((!expanded) ? -1 : 1);
                if (signedPreviewHeight != m_CachedPref)
                {
                    m_CachedPref = signedPreviewHeight;
                    EditorPrefs.SetFloat(m_PrefName, m_CachedPref);
                }
            }

            s_CurrentPreviewHeight = previewHeight;
            return previewHeight;
        }

        /// <summary>预览区是否已展开。</summary>
        public bool GetExpanded()
        {
            if (GUIUtility.hotControl == ControlId)
            {
                return s_CurrentPreviewHeight > 0f;
            }

            return m_CachedPref > 0f;
        }

        /// <summary>取得预览区域的显示尺寸。</summary>
        public float GetPreviewSize()
        {
            if (GUIUtility.hotControl == ControlId)
            {
                return Mathf.Max(0f, s_CurrentPreviewHeight);
            }

            return Mathf.Max(0f, m_CachedPref);
        }

        /// <summary>记录拖动前预览是否展开。</summary>
        public bool GetExpandedBeforeDragging()
        {
            return m_CachedPref > 0f;
        }

        /// <summary>设置预览区的展开状态。</summary>
        public void SetExpanded(bool expanded)
        {
            m_CachedPref = Mathf.Abs(m_CachedPref) * (float)((!expanded) ? -1 : 1);
            EditorPrefs.SetFloat(m_PrefName, m_CachedPref);
        }

        /// <summary>切换预览区的折叠状态。</summary>
        public void ToggleExpanded()
        {
            m_CachedPref = -m_CachedPref;
            EditorPrefs.SetFloat(m_PrefName, m_CachedPref);
        }

        /// <summary>按像素调整预览尺寸并处理折叠。</summary>
        public static float PixelPreciseCollapsibleSlider(int id, Rect position, float value, float min, float max,
            ref bool expanded)
        {
            Event current = Event.current;
            switch (current.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (GUIUtility.hotControl == 0 && current.button == 0 && position.Contains(current.mousePosition))
                    {
                        GUIUtility.hotControl = id;
                        s_MouseDownY = current.mousePosition.y;
                        s_ValueAtMouseDown = value;
                        s_MouseDragged = false;
                        current.Use();
                    }

                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == id)
                    {
                        GUIUtility.hotControl = 0;
                        if (!s_MouseDragged)
                        {
                            expanded = !expanded;
                        }

                        current.Use();
                    }

                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == id)
                    {
                        value = Mathf.Clamp(
                            current.mousePosition.y - s_MouseDownY +
                            s_ValueAtMouseDown, min, max - 1f);
                        GUI.changed = true;
                        s_MouseDragged = true;
                        current.Use();
                    }

                    break;
                case EventType.Repaint:
                    if (GUIUtility.hotControl == 0)
                    {
                        EditorGUIUtility.AddCursorRect(position, MouseCursor.SplitResizeUpDown);
                    }

                    if (GUIUtility.hotControl == id)
                    {
                        EditorGUIUtility.AddCursorRect(
                            new Rect(position.x, position.y - 100f, position.width, position.height + 200f),
                            MouseCursor.SplitResizeUpDown);
                    }

                    break;
            }

            return value;
        }
    }
}