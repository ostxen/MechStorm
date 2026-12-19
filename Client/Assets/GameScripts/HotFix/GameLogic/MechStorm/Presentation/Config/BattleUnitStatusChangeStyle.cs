using System.Collections.Generic;
using UnityEngine;

namespace MechStorm.Presentation.Config
{
    /// <summary>每段从前段实时右端开始，时间相对展开阶段归一化。</summary>
    [System.Serializable]
    public sealed class PopupBand
    {
        /// <summary>仅供编辑器识别的名称。</summary>
        public string Name = "色段";
        /// <summary>含透明度的色段颜色。</summary>
        public Color Tint = Color.white;
        /// <summary>铺满时的相对宽度，全零时均分。</summary>
        [Min(0)] public float Weight = 25;
        /// <summary>开始时刻占展开时间的比例。</summary>
        [Range(0, 1)] public float Start;
        /// <summary>增长时长占展开时间的比例。</summary>
        [Range(0, 1)] public float Length = 1;
        /// <summary>局部时间对应的宽度比例。</summary>
        public AnimationCurve Growth = AnimationCurve.EaseInOut(0, 0, 1, 1);

        /// <summary>独立计算段宽，铺满后不受曲线末值影响。</summary>
        public float Progress(float expand)
        {
            if (expand >= 1) return 1;
            if (expand <= Start) return 0;
            if (expand >= Start + Length) return 1;
            return Mathf.Clamp01(Growth.Evaluate((expand - Start) / Length));
        }
    }

    /// <summary>首条底板只在展开阶段变化，收束后不回退。</summary>
    public enum PopupBackgroundMode { Follow, Full, Independent }

    /// <summary>图文起点与扫光阶段对齐，不依赖当前色段数。</summary>
    public enum PopupTextOrigin { Start, Progress, Full, Reveal }

    /// <summary>阶段时间用秒，段内时间用比例，缩放总时长不改变入队间隔。</summary>
    public sealed class BattleUnitStatusPopupStyle : ScriptableObject
    {
        /// <summary>首条展开及旧条让位秒数。</summary>
        [Min(.01f)] public float Expand = .16f;
        /// <summary>铺满后的额外秒数，零表示立即收束。</summary>
        [Min(0)] public float FullHold = .05f;
        /// <summary>首条收束与后续条淡入秒数。</summary>
        [Min(.01f)] public float Reveal = .16f;
        /// <summary>图文停留秒数。</summary>
        [Min(0)] public float Hold = .8f;
        /// <summary>整条淡出秒数。</summary>
        [Min(.01f)] public float Fade = .25f;
        /// <summary>同机兵最短入场间隔。</summary>
        [Min(.01f)] public float Interval = .30f;
        /// <summary>单机兵可同时显示的条数。</summary>
        [Min(1)] public int MaxVisible = 3;
        /// <summary>相对常驻条的初始高度。</summary>
        public float StartOffset = 40;
        /// <summary>单条生命周期内的上移距离。</summary>
        public float RiseDistance = 42;
        /// <summary>相邻条目的堆叠间距。</summary>
        public float Spacing = 52;
        /// <summary>全生命周期的上飘进度。</summary>
        public AnimationCurve Rise = new(new Keyframe(0, 0), new Keyframe(.22f, .48f), new Keyframe(.81f, .57f), new Keyframe(1, 1));
        /// <summary>铺满时仍停留在展开末帧，收束从此时才开始。</summary>
        public float RevealStart => Expand + FullHold;
        /// <summary>数值动画以收束结束为零点。</summary>
        public float HoldStart => RevealStart + Reveal;
        /// <summary>同一机兵的排队时间不计入本条时长。</summary>
        public float Duration => HoldStart + Hold + Fade;

        /// <summary>跟随模式使用多色段合成的实际前沿。</summary>
        public PopupBackgroundMode BackgroundMode;
        /// <summary>独立背景起点占展开阶段的比例。</summary>
        [Range(0, 1)] public float BackgroundStart;
        /// <summary>独立背景增长窗口，不跨入收束。</summary>
        [Range(0, 1)] public float BackgroundLength = 1;
        /// <summary>独立窗口内的裁剪进度，不拉伸底图。</summary>
        public AnimationCurve BackgroundGrowth = AnimationCurve.EaseInOut(0, 0, 1, 1);
        /// <summary>图文渐入的时间参照点。</summary>
        public PopupTextOrigin TextOrigin = PopupTextOrigin.Full;
        /// <summary>指定展开进度以展开时间归一化。</summary>
        [Range(0, 1)] public float TextProgress = .7f;
        /// <summary>从选定节点向后延迟的秒数。</summary>
        [Min(0)] public float TextDelay;
        /// <summary>从透明到目标值的秒数。</summary>
        [Min(0)] public float TextLength = .05f;
        /// <summary>图文必须在正式停留前完成入场。</summary>
        public float TextAnchor => TextOrigin switch
        {
            PopupTextOrigin.Start => 0,
            PopupTextOrigin.Progress => Expand * TextProgress,
            PopupTextOrigin.Full => Expand,
            _ => RevealStart
        };

        /// <summary>收束期间保持铺满，避免随左边界把底板一起收走。</summary>
        public float BackgroundEnd(float expand, float front)
        {
            if (expand >= 1 || BackgroundMode == PopupBackgroundMode.Full) return 1;
            if (BackgroundMode == PopupBackgroundMode.Follow) return front;
            return WindowProgress(expand - BackgroundStart, Mathf.Min(BackgroundLength, 1 - BackgroundStart), BackgroundGrowth);
        }

        /// <summary>两个图文区域共用同一渐入包络，延迟期间已扫过的部分也不会早显。</summary>
        public float TextEntrance(float age)
        {
            float start = Mathf.Min(HoldStart, TextAnchor + TextDelay);
            return WindowProgress(age - start, Mathf.Min(TextLength, HoldStart - start), TextFade);
        }

        /// <summary>零时长在起点直接完成，曲线只作用于窗口内部。</summary>
        private static float WindowProgress(float elapsed, float length, AnimationCurve curve)
        {
            if (elapsed < 0) return 0;
            if (elapsed >= length) return 1;
            return Mathf.Clamp01(curve.Evaluate(elapsed / length));
        }

        /// <summary>留空使用纯色，带边框的贴图按九宫格拉伸。</summary>
        public Sprite BackgroundSprite;
        /// <summary>底板颜色也作为贴图的乘色。</summary>
        public Color Background = new Color32(21, 24, 32, 182);
        /// <summary>不覆盖资源标签的独立颜色。</summary>
        public Color TextColor = Color.white;
        /// <summary>标题的最大字号。</summary>
        [Range(14, 32)] public float FontSize = 22;
        /// <summary>不影响首字徽标的图标尺寸。</summary>
        [Range(16, 48)] public float IconSize = 44;
        /// <summary>从左到右排列的首条扫光。</summary>
        public List<PopupBand> Bands = new()
        {
            new PopupBand { Name = "普通金", Weight = 75, Tint = new Color32(255, 196, 59, 178) },
            new PopupBand { Name = "高亮金", Weight = 25, Tint = new Color32(255, 241, 173, 202) }
        };
        /// <summary>展开和收束期间的底板透明度倍率。</summary>
        public AnimationCurve BackOpacity = AnimationCurve.Constant(0, 1, 1);
        /// <summary>收束期各分界向右推进的比例。</summary>
        public AnimationCurve GoldAdvance = AnimationCurve.EaseInOut(0, 0, .75f, 1);
        /// <summary>收束期图文揭示的左侧扫光边界。</summary>
        public AnimationCurve Sweep = AnimationCurve.EaseInOut(0, 0, 1, 1);
        /// <summary>扫光覆盖下的图文不透明度，不含上层色段自身的遮挡。</summary>
        [Range(0, 1)] public float CoveredOpacity = .2f;
        /// <summary>局部渐入曲线，延迟与持续时间独立配置。</summary>
        public AnimationCurve TextFade = AnimationCurve.EaseInOut(0, 0, 1, 1);
        /// <summary>左边界扫过后，从覆盖区不透明度渐变到完全显露。</summary>
        public AnimationCurve TextOpacity = new(new Keyframe(0, 0, .7f, .7f), new Keyframe(.25f, .30f, 1.5f, 1.5f),
            new Keyframe(.5f, .70f, 1.4f, 1.4f), new Keyframe(.75f, .95f, .5f, .5f), new Keyframe(1, 1));

        /// <summary>停留开始到数值切换的时间占比。</summary>
        [Header("数值切换（相对停留阶段）")]
        [Range(0, 1)] public float ValueDelay = .25f;
        /// <summary>数值过渡占停留时间的比例。</summary>
        [Range(0, 1)] public float ValueLength = .2f;
        /// <summary>新旧数值的垂直间隔。</summary>
        public float ValueDistance = 22;
        /// <summary>固定值和变化值共用的颜色。</summary>
        public Color ValueColor = new Color32(255, 216, 114, 255);
        /// <summary>零表示沿用标题字号，旧样式无需重新配置。</summary>
        [Range(0, 32)] public float ValueFontSize;
        /// <summary>新旧值共用的位移进度。</summary>
        public AnimationCurve ValueMove = AnimationCurve.EaseInOut(0, 0, 1, 1);
        /// <summary>新值透明度，旧值使用补值。</summary>
        public AnimationCurve ValueOpacity = AnimationCurve.Linear(0, 0, 1, 1);
        /// <summary>新值正向采样，旧值反向采样。</summary>
        public AnimationCurve ValueScale = AnimationCurve.Linear(0, .85f, 1, 1);

        /// <summary>Inspector 可直接清空列表或将段尾拖出阶段，保持与预览相同的约束。</summary>
        private void OnValidate()
        {
            if (ValueFontSize > 0) ValueFontSize = Mathf.Max(14, ValueFontSize);
            if (Bands.Count == 0) Bands.Add(new PopupBand());
            foreach (var band in Bands) band.Length = Mathf.Min(band.Length, 1 - band.Start);
            BackgroundLength = Mathf.Min(BackgroundLength, 1 - BackgroundStart);
            ValueLength = Mathf.Min(ValueLength, 1 - ValueDelay);
        }

        /// <summary>等比缩放五阶段，保留最短动画时间。</summary>
        public void ScaleDuration(float duration)
        {
            float factor = Mathf.Max(duration / Duration, .01f / Mathf.Min(Expand, Mathf.Min(Reveal, Fade)));
            Expand *= factor;
            FullHold *= factor;
            TextDelay *= factor;
            TextLength *= factor;
            Reveal *= factor;
            Hold *= factor;
            Fade *= factor;
        }
    }
}
