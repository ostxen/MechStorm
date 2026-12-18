#if UNITY_EDITOR || DEVELOPMENT_BUILD
using MechStorm.TransientNotifications.Core;
using MechStorm.TransientNotifications.Presentation;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MechStorm.TransientNotifications.Debugging
{
    /// <summary>只接收已格式化文本，不依赖任何战斗类型。</summary>
    internal sealed class DebugTransientNotificationFeed : StackedTransientNotificationPresenter<string, TextMeshProUGUI>
    {
        /// <summary>窗口负责父节点和字体资源的生命周期。</summary>
        private readonly Transform _parent;
        /// <summary>由显示宿主选择字体。</summary>
        private readonly TMP_FontAsset _font;
        /// <summary>同窗复用文字行。</summary>
        private readonly Stack<TextMeshProUGUI> _free = new();

        /// <summary>满载时让最旧消息让位。</summary>
        public DebugTransientNotificationFeed(Transform parent, TMP_FontAsset font) : base(6, 0, TransientNotificationStackDirection.Down, 30, 0, TransientNotificationOverflowPolicy.DropOldest)
        {
            _parent = parent;
            _font = font;
        }

        /// <summary>非交互文本不参与指针检测。</summary>
        protected override TextMeshProUGUI AcquireView(string content, bool first)
        {
            var row = _free.Count == 0 ? CreateRow() : _free.Pop();
            row.text = content;
            row.gameObject.SetActive(true);
            return row;
        }

        /// <summary>在状态窗内生成临时文本，不修改窗口预制体。</summary>
        private TextMeshProUGUI CreateRow()
        {
            var go = new GameObject("DebugFeedRow", typeof(RectTransform));
            go.transform.SetParent(_parent, false);
            var row = go.AddComponent<TextMeshProUGUI>();
            row.font = _font;
            row.fontSize = 20;
            row.raycastTarget = false;
            row.enableWordWrapping = false;
            row.overflowMode = TextOverflowModes.Ellipsis;
            row.alignment = TextAlignmentOptions.MidlineLeft;
            var rect = row.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(540, 30);
            row.color = new Color32(255, 233, 154, 255);
            return row;
        }

        /// <summary>即时排版避免同帧的大批日志重叠，末尾四分之一秒淡出。</summary>
        protected override void ApplyViewState(TextMeshProUGUI item, int index, float offset)
        {
            item.rectTransform.anchoredPosition = new Vector2(24, -150 + offset);
            item.alpha = Mathf.Clamp01(GetRemainingTime(index) * 4);
        }

        /// <summary>窗口关闭时由父节点销毁全部文本。</summary>
        protected override void ReleaseView(TextMeshProUGUI item)
        {
            item.gameObject.SetActive(false);
            _free.Push(item);
        }
    }
}
#endif
