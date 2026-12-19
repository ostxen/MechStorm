using MechStorm.Presentation.Config;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameLogic
{
    /// <summary>跟随机兵头顶、短暂显示后自动消失的单条状态变化提示。</summary>
    public sealed class BattleUnitStatusPopup : UIWidget
    {
        /// <summary>统一控制图文透明度。</summary>
        private CanvasGroup _group;
        /// <summary>独立上移的容器。</summary>
        private RectTransform _motion;
        /// <summary>首条扫光与后续条目共用的主图文。</summary>
        private PopupContentView _revealedView;
        /// <summary>扫光覆盖区独立采样，避免改变已扫过部分的透明度。</summary>
        private PopupContentView _coveredView;
        /// <summary>覆盖区左边界相对飘条的比例。</summary>
        private float _left;
        /// <summary>金色扫光的左右边界。</summary>
        private RectTransform _reveal;
        /// <summary>保持完整宽度的底板。</summary>
        private Image _background;
        /// <summary>只改变可见范围，九宫格底图仍按最终宽度绘制。</summary>
        private RectTransform _backgroundClip;
        /// <summary>按峰值保留可复用的色块。</summary>
        private readonly List<Image> _bands = new();
        /// <summary>缓存绝对分界，避免将中间值写进布局。</summary>
        private readonly List<float> _edges = new();
        /// <summary>入场时确定的非负权重总和。</summary>
        private float _total;
        /// <summary>只有同机兵连续提示的首条需要扫光。</summary>
        private bool _isFirst;

        /// <summary>首次注册 Widget 时绑定预制体。</summary>
        protected override void BindMemberProperty()
        {
            _group = gameObject.GetComponent<CanvasGroup>();
            _motion = FindChildComponent<RectTransform>("MotionRoot");
            _revealedView = new PopupContentView(this, FindChildComponent<RectTransform>(_motion, "ContentMask"));
            _reveal = FindChildComponent<RectTransform>(_motion, "Reveal");
            _bands.Add(FindChildComponent<Image>(_reveal, "ColorBandTemplate"));
            _background = FindChildComponent<Image>(_motion, "Background");
            _backgroundClip = (RectTransform)new GameObject("BackgroundClip", typeof(RectTransform), typeof(RectMask2D)).transform;
            _backgroundClip.SetParent(_motion, false);
            _backgroundClip.SetAsFirstSibling();
            _backgroundClip.anchorMin = Vector2.zero;
            _backgroundClip.anchorMax = Vector2.one;
            _backgroundClip.sizeDelta = Vector2.zero;
            _background.rectTransform.SetParent(_backgroundClip, false);
        }

        /// <summary>图文和资源共用模板，复用时重设两块文字区域和遮罩尺寸。</summary>
        internal void Bind(BattleUnitStatusPopupContent data, bool isFirst, BattleUnitStatusPopupStyle style)
        {
            _isFirst = isFirst;
            if (isFirst && _coveredView == null)
            {
                var copy = Object.Instantiate((RectTransform)_motion.Find("ContentMask"), _motion, false);
                copy.name = "CoveredContent";
                copy.SetSiblingIndex(_reveal.GetSiblingIndex());
                _coveredView = new PopupContentView(this, copy);
            }
            float width = _revealedView.Bind(data, style, isFirst);
            if (isFirst) _coveredView.Bind(data, style, true, width);
            rectTransform.sizeDelta = new Vector2(width, 48);
            _background.sprite = style.BackgroundSprite;
            _background.type = _background.hasBorder ? Image.Type.Sliced : Image.Type.Simple;
            _background.rectTransform.sizeDelta = new Vector2(width, 40);
            if (isFirst) BindBands(style);
            transform.SetAsLastSibling();
        }

        /// <summary>模板作为第一段，额外色段只在首次需要时创建。</summary>
        private void BindBands(BattleUnitStatusPopupStyle style)
        {
            _total = 0;
            for (int i = 0; i < style.Bands.Count; i++)
            {
                var band = style.Bands[i];
                if (i == _bands.Count) _bands.Add(Object.Instantiate(_bands[0], _reveal, false));
                if (i == _edges.Count) _edges.Add(0);
                _bands[i].color = band.Tint;
                _total += Mathf.Max(0, band.Weight);
            }
            for (int i = 0; i < _bands.Count; i++) _bands[i].enabled = i < style.Bands.Count;
        }

        /// <summary>文字固定在左端，遮罩变宽时不挤压字形。</summary>
        private static void Place(TextMeshProUGUI text, float x, float y, float width, float height)
        {
            text.rectTransform.anchoredPosition = new Vector2(x, y);
            text.rectTransform.sizeDelta = new Vector2(width, height);
        }

        /// <summary>资源种类决定标签颜色，增减方向独立决定符号和箭头。</summary>
        private static string ResourceLine(string source, bool pp, int delta)
        {
            string resource = pp ? "<color=#52E5DB>PP</color>" : "<color=#FFCD57>AP</color>";
            string change = delta > 0 ? $"<color=#63DB93>+{delta} ↑</color>" : $"<color=#FF626B>{delta} ↓</color>";
            return $"<noparse>{source}</noparse> {resource} {change}";
        }

        /// <summary>在常驻条投影之后同步位置与镜头缩放。</summary>
        internal void Project(RectTransform bar)
        {
            rectTransform.anchoredPosition = bar.anchoredPosition;
            rectTransform.localScale = bar.localScale;
            if (_isFirst && _reveal.gameObject.activeSelf) _coveredView.ClipLeft(_left * rectTransform.rect.width * bar.localScale.x);
            if (Visible != bar.gameObject.activeSelf) Visible = bar.gameObject.activeSelf;
        }

        /// <summary>展开时裁剪底板，收束时只移动图文和扫光的分界。</summary>
        internal void Sample(float age, float stack, BattleUnitStatusPopupStyle style)
        {
            if (_isFirst && age < style.HoldStart)
            {
                SampleSweep(age, style);
            }
            else
            {
                _reveal.gameObject.SetActive(false);
                _backgroundClip.anchorMax = Vector2.one;
                _background.color = style.Background;
                _revealedView.Sample(1, 1, age, style);
                if (_isFirst && _left < 1) _coveredView.FinishSweep();
                _left = 1;
            }
            // 等前一条开始让位后再淡入，避免两层文字叠读。
            float enter = _isFirst ? 1 : Mathf.SmoothStep(0, 1, (age - style.Expand * .5f) / style.Reveal);
            _group.alpha = enter * Mathf.Clamp01((style.Duration - age) / style.Fade);
            float rise = style.Rise.Evaluate(age / style.Duration) * style.RiseDistance;
            _motion.anchoredPosition = Vector2.up * (style.StartOffset + stack + rise);
        }

        /// <summary>各段独立计时，宽度累加而非覆盖，收束时分界依次移出右端。</summary>
        private void SampleSweep(float age, BattleUnitStatusPopupStyle style)
        {
            float expand = Mathf.Clamp01(age / style.Expand);
            float sweep = Mathf.Clamp01((age - style.RevealStart) / style.Reveal);
            float left = sweep <= 0 ? 0 : Mathf.Clamp01(style.Sweep.Evaluate(sweep));
            Color background = style.Background;
            background.a *= Mathf.Clamp01(style.BackOpacity.Evaluate((expand + sweep) * .5f));
            _background.color = background;
            float advance = sweep <= 0 ? 0 : Mathf.Clamp01(style.GoldAdvance.Evaluate(sweep));
            float right = 0;
            int count = style.Bands.Count;
            for (int i = 0; i < count; i++)
            {
                var band = style.Bands[i];
                float share = _total > 0 ? Mathf.Max(0, band.Weight) / _total : 1f / count;
                right += share * band.Progress(expand);
                _edges[i] = right;
            }
            _left = left;
            _backgroundClip.anchorMax = new Vector2(style.BackgroundEnd(expand, right), 1);
            float entrance = style.TextEntrance(age);
            _coveredView.Sample(right > left ? right : 0, entrance * style.CoveredOpacity, age, style);
            _revealedView.Sample(left, entrance * Mathf.Lerp(style.CoveredOpacity, 1, style.TextOpacity.Evaluate(sweep)), age, style);
            _reveal.gameObject.SetActive(right > left);
            _reveal.anchorMin = new Vector2(left, 0);
            _reveal.anchorMax = new Vector2(right, 1);
            float previous = 0;
            for (int i = 0; i < count; i++)
            {
                var rect = _bands[i].rectTransform;
                float fraction = right > 0 ? _edges[i] / right : 0;
                float end = Mathf.Lerp(fraction, 1, advance);
                rect.anchorMin = new Vector2(previous, 0);
                rect.anchorMax = new Vector2(end, 1);
                previous = end;
            }
        }

        /// <summary>空闲实例不持有上次状态的外部图标。</summary>
        internal void Recycle()
        {
            Visible = false;
            _revealedView.Recycle();
            _coveredView?.Recycle();
            _background.sprite = null;
        }

        /// <summary>两侧共用同一份入场快照和宽度，只让裁剪范围与透明度不同。</summary>
        private sealed class PopupContentView
        {
            /// <summary>图文只裁剪不拉伸。</summary>
            private readonly RectTransform _mask;
            /// <summary>与色块边界同步的图文裁剪。</summary>
            private readonly RectMask2D _clip;
            /// <summary>状态名称。</summary>
            private readonly TextMeshProUGUI _label;
            /// <summary>可选的正式状态图标。</summary>
            private readonly Image _icon;
            /// <summary>无图标时使用首字。</summary>
            private readonly TextMeshProUGUI _initial;
            /// <summary>仅控制被揭示的图文，不影响底板。</summary>
            private readonly CanvasGroup _canvasGroup;
            /// <summary>固定宽度的数值区域。</summary>
            private readonly RectTransform _values;
            /// <summary>共用同一锚点的前后数值。</summary>
            private readonly TextMeshProUGUI _before, _after;
            /// <summary>只在新旧值不同时计算过渡。</summary>
            private bool _changing;
            /// <summary>首字徽标底色。</summary>
            private readonly GameObject _badge;
            /// <summary>首字徽标外框。</summary>
            private readonly GameObject _border;

            /// <summary>同一模板的两份图文分别位于扫光下方和扫过区。</summary>
            public PopupContentView(BattleUnitStatusPopup owner, RectTransform mask)
            {
                _mask = mask;
                _clip = _mask.GetComponent<RectMask2D>();
                _values = owner.FindChildComponent<RectTransform>(_mask, "ValueGroup");
                _before = owner.FindChildComponent<TextMeshProUGUI>(_values, "Before");
                _after = owner.FindChildComponent<TextMeshProUGUI>(_values, "After");
                _canvasGroup = _mask.GetComponent<CanvasGroup>();
                _label = owner.FindChildComponent<TextMeshProUGUI>(_mask, "StatusName");
                _icon = owner.FindChildComponent<Image>(_mask, "Icon");
                _initial = owner.FindChildComponent<TextMeshProUGUI>(_mask, "Initial");
                _badge = _mask.Find("Badge").gameObject;
                _border = _mask.Find("BadgeBorder").gameObject;
            }

            /// <summary>只在主图层测量标题，覆盖层沿用主图层宽度。</summary>
            public float Bind(BattleUnitStatusPopupContent data, BattleUnitStatusPopupStyle style, bool clip, float width = 0)
            {
                _clip.enabled = clip;
                bool resource = data.Resource.HasValue;
                bool badge = !resource && !data.Icon;
                _badge.SetActive(badge);
                _border.SetActive(badge);
                _icon.sprite = data.Icon;
                _icon.enabled = data.Icon != null;
                _icon.rectTransform.sizeDelta = Vector2.one * style.IconSize;
                _icon.rectTransform.anchoredPosition = new Vector2(34 - style.IconSize * .5f, 0);
                _initial.enabled = badge;
                _initial.text = badge ? System.Globalization.StringInfo.GetNextTextElement(data.Title) : string.Empty;
                _label.fontSizeMax = style.FontSize;
                _label.color = style.TextColor;
                _label.text = resource ? ResourceLine(data.Title, data.Resource == PopupResource.PP, data.Delta) : data.Title;
                float valueWidth = BindValue(data, style);
                float start = resource ? 20 : 60;
                if (width == 0) width = Mathf.Clamp(Mathf.Ceil(_label.preferredWidth) + start + 20 + valueWidth, resource ? 212 : 148, 340);
                Place(_label, start, 0, width - start - valueWidth - 12, 40);
                _values.anchoredPosition = new Vector2(width - valueWidth - 4, 0);
                return width;
            }

            /// <summary>新旧数值共用固定的右侧空间，10 到 9 时标题不会跳动。</summary>
            private float BindValue(BattleUnitStatusPopupContent data, BattleUnitStatusPopupStyle style)
            {
                _values.gameObject.SetActive(data.Before.HasValue);
                _changing = data.After.HasValue && data.Before != data.After;
                if (!data.Before.HasValue) return 0;
                _before.fontSizeMax = _after.fontSizeMax = style.ValueFontSize > 0 ? style.ValueFontSize : style.FontSize;
                _before.color = _after.color = style.ValueColor;
                _before.text = data.Before.ToString();
                _after.text = _changing ? data.After.ToString() : string.Empty;
                _after.enabled = _changing;
                _before.alpha = style.ValueColor.a;
                _before.rectTransform.anchoredPosition = Vector2.zero;
                _before.rectTransform.localScale = Vector3.one;
                float width = Mathf.Clamp(Mathf.Ceil(Mathf.Max(_before.preferredWidth, _after.preferredWidth)) + 6, 24, 150);
                _values.sizeDelta = new Vector2(width, 40);
                return width + 8;
            }

            /// <summary>以左侧为固定排版原点，右界决定裁剪范围。</summary>
            public void Sample(float end, float alpha, float age, BattleUnitStatusPopupStyle style)
            {
                _mask.anchorMax = new Vector2(end, 1);
                _canvasGroup.alpha = alpha;
                if (_changing) SampleValue(age, style);
            }

            /// <summary>左裁剪使用画布单位，需与机兵投影缩放同步。</summary>
            public void ClipLeft(float offset)
            {
                if (_clip.padding.x != offset) _clip.padding = new Vector4(offset, 0, 0, 0);
            }

            /// <summary>池中不保留外部图标。</summary>
            public void Recycle()
            {
                _icon.sprite = null;
                FinishSweep();
            }

            /// <summary>回池或扫光结束时清除裁剪宽度，后续条目不应残留本次内容。</summary>
            public void FinishSweep() => _mask.anchorMax = Vector2.up;

            /// <summary>在停留窗口内交叉淡入淡出，不移动标题。</summary>
            private void SampleValue(float age, BattleUnitStatusPopupStyle style)
            {
                float delay = Mathf.Clamp01(style.ValueDelay);
                float start = style.HoldStart + style.Hold * delay;
                float duration = style.Hold * Mathf.Clamp(style.ValueLength, 0, 1 - delay);
                float t = age < start ? 0 : duration <= 0 ? 1 : Mathf.Clamp01((age - start) / duration);
                float move = style.ValueMove.Evaluate(t);
                float alpha = Mathf.Clamp01(style.ValueOpacity.Evaluate(t));
                _before.alpha = style.ValueColor.a * (1 - alpha);
                _after.alpha = style.ValueColor.a * alpha;
                _before.rectTransform.anchoredPosition = Vector2.up * (style.ValueDistance * move);
                _after.rectTransform.anchoredPosition = Vector2.up * (style.ValueDistance * (move - 1));
                _before.rectTransform.localScale = Vector3.one * style.ValueScale.Evaluate(1 - t);
                _after.rectTransform.localScale = Vector3.one * style.ValueScale.Evaluate(t);
            }
        }
    }
}
