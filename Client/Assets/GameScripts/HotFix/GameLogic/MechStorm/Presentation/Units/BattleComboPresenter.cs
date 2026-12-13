using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MechStorm.Presentation.Units
{
    /// <summary>一次攻击内所有目标共享计数，数字消失不撤销已经消费的伤害。</summary>
    public sealed class BattleComboPresenter : IDisposable
    {
        private const float PulseSeconds = 0.16f;
        private const float HoldSeconds = 1.2f;
        private const float FadeSeconds = 0.25f;
        private readonly HashSet<int> _records = new();
        private readonly CanvasGroup _group;
        private readonly TextMeshProUGUI _hits, _damage;
        private float _pulseAge, _finishAge;
        private bool _finished, _dirty;

        public int Count { get; private set; }
        public long Total { get; private set; }
        public int Consumed => _records.Count;
        public bool Visible => _group.alpha > 0;

        public BattleComboPresenter(Canvas canvas, TMP_FontAsset digits, Font captions)
        {
            var root = CreateRect("BattleCombo", canvas.transform, new Vector2(1, 0.36f), -24, 0, 225, 104);
            _group = root.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _group.alpha = 0;
            _hits = CreateValue("Hits", digits, 24, 50, new Color32(255, 205, 94, 255));
            _damage = CreateValue("Total", digits, -23, 34, new Color32(255, 224, 140, 255));
            CreateCaption("连击", captions, 20, 22);
            CreateCaption("总伤害", captions, -25, 17);
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchor, float x, float y, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(1, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        private TextMeshProUGUI CreateValue(string name, TMP_FontAsset font, float y, int size, Color32 color)
        {
            var rect = CreateRect(name, _group.transform, new Vector2(1, 0.5f), -68, y, 157, size + 10);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = text.fontSizeMax = size;
            text.fontSizeMin = 10;
            text.enableAutoSizing = true;
            text.enableWordWrapping = false;
            text.alignment = TextAlignmentOptions.Right;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        private void CreateCaption(string title, Font font, float y, int size)
        {
            var rect = CreateRect(title, _group.transform, new Vector2(1, 0.5f), 0, y, 62, 38);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleLeft;
            text.color = new Color32(255, 242, 208, 255);
            text.text = title;
            text.raycastTarget = false;
        }

        public void BeginAttack()
        {
            _records.Clear();
            Count = 0;
            Total = 0;
            _dirty = _finished = false;
            _group.alpha = 0;
        }

        /// <summary>返回值同时控制局部飘字。零伤害可显示一次，但不增加有效连击。</summary>
        public bool TryRecord(int recordId, int damage)
        {
            if (damage < 0) throw new ArgumentOutOfRangeException(nameof(damage));
            if (_finished || !_records.Add(recordId)) return false;
            if (damage == 0) return true;
            Count++;
            Total += damage;
            _dirty = true;
            _pulseAge = 0;
            return true;
        }

        /// <summary>仅显式结束才启动保留时间，长段间隔不应触发淡出。</summary>
        public void EndAttack()
        {
            if (_finished) return;
            _finished = true;
            _finishAge = 0;
        }

        /// <summary>同帧先提交全部记录再刷新一次，动画不逐条排队。</summary>
        public void Tick(float deltaTime)
        {
            if (_dirty)
            {
                _hits.text = Count.ToString(CultureInfo.InvariantCulture);
                _damage.text = Total.ToString(CultureInfo.InvariantCulture);
                _group.alpha = 1;
                _dirty = false;
            }
            if (!Visible) return;
            _pulseAge += deltaTime;
            float remaining = 1 - Mathf.Clamp01(_pulseAge / PulseSeconds);
            _hits.transform.localScale = _damage.transform.localScale = Vector3.one * (1 + 0.14f * remaining * remaining);
            if (!_finished) return;
            _finishAge += deltaTime;
            _group.alpha = 1 - Mathf.Clamp01((_finishAge - HoldSeconds) / FadeSeconds);
        }

        public void Dispose()
        {
            if (!_group) return;
            _group.gameObject.SetActive(false);
            if (Application.isPlaying) Object.Destroy(_group.gameObject);
            else Object.DestroyImmediate(_group.gameObject);
        }
    }
}
