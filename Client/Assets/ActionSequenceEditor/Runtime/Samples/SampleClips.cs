using System;
using ActionSequenceEditor.Model;
using System.Collections.Generic;
using UnityEngine;

namespace ActionSequenceEditor.Samples
{
    /// <summary>示例字段可选择的输入类型。</summary>
    public static class FeatureSampleModes
    {
        /// <summary>供界面显示的文字。</summary>
        [MenuName("文字"), OptionSort(0)] public const int Text = 0;
        /// <summary>数值输入模式对应的选项值。</summary>
        [MenuName("数值"), OptionSort(1)] public const int Number = 1;
        /// <summary>资源输入模式对应的选项值。</summary>
        [MenuName("资源路径（不执行）"), OptionSort(2)] public const int Resource = 2;
    }

    /// <summary>样例中可编辑的一组键值参数。</summary>
    [Serializable]
    public sealed class FeatureSampleParameter
    {
        /// <summary>样例参数的名称。</summary>
        [MenuName("键")] public string Key = "参数";
        /// <summary>与参数名一同保存的数值。</summary>
        [MenuName("值")] public float Value = 1;
    }

    /// <summary>样例预览使用的方向选项。</summary>
    public enum FeatureSampleDirection { Forward, Backward, Both }

    /// <summary>用于演示时序和字段编辑的区间片段。</summary>
    [Serializable, Name("体验区间"), Category("体验区间"), Attachable(typeof(SampleIntervalTrack)), ActionSequenceEditor.Color(0.3f, 0.65f, 1)]
    public sealed class FeatureSampleInterval : CrossBlendClip
    {
        /// <summary>描述当前样例的标题。</summary>
        [MenuName("标题")] public string Caption = "新建区间";
        /// <summary>Mode 控制 Inspector 显示哪个字段，不会清空另外两个字段的值。</summary>
        [MenuName("显示模式"), OptionParam(typeof(FeatureSampleModes))] public int Mode;
        /// <summary>向用户显示的消息。</summary>
        [MenuName("说明文字"), OptionRelateParam("Mode", FeatureSampleModes.Text)] public string Message = "可编辑的文字";
        /// <summary>样例的数值参数。</summary>
        [MenuName("数值"), OptionRelateParam("Mode", FeatureSampleModes.Number)] public float Amount = 10;
        /// <summary>样例引用资源的项目路径。</summary>
        [MenuName("资源路径"), SelectObjectPath(typeof(AudioClip)), OptionRelateParam("Mode", FeatureSampleModes.Resource)] public string ResourcePath = "";
        /// <summary>预览强度参数。</summary>
        [MenuName("强度"), UnityEngine.Range(0f, 1f)] public float Gain = 1;
        /// <summary>用于演示整数输入的样例数量。</summary>
        [MenuName("次数")] public int Count = 3;
        /// <summary>样例展示时使用的方向。</summary>
        [MenuName("方向")] public FeatureSampleDirection Direction = FeatureSampleDirection.Forward;
        /// <summary>是否将此片段显示在样例预览中。</summary>
        [MenuName("启用状态显示")] public bool ShowInPreview = true;
        /// <summary>预览对象的颜色。</summary>
        [MenuName("颜色")] public Color Tint = new Color(0.4f, 0.65f, 1);
        /// <summary>样例的位置或时间偏移。</summary>
        [MenuName("偏移")] public Vector3 Offset = Vector3.zero;
        /// <summary>样例可编辑的数值范围。</summary>
        [MenuName("范围")] public Vector2 Range = new Vector2(0, 1);
        /// <summary>样例用于插值的曲线。</summary>
        [MenuName("变化曲线")] public AnimationCurve Curve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        /// <summary>供集合编辑演示的参数列表。</summary>
        [MenuName("参数列表")] public List<FeatureSampleParameter> Parameters = new List<FeatureSampleParameter>
        {
            new FeatureSampleParameter { Key = "幅度", Value = 1 },
            new FeatureSampleParameter { Key = "频率", Value = 2 }
        };
        /// <summary>时间轴上的时长（秒）。</summary>
        public override float Length { get => length; set => length = Mathf.Max(0.01f, value); }
        /// <summary>节点配置是否有效。</summary>
        public override bool IsValid => true;
        /// <summary>对节点内容的简短说明。</summary>
        public override string Info => Caption;
    }

    /// <summary>样例预览根据播放头位置显示标记，不派发游戏事件。</summary>
    [Serializable, Name("体验点事件"), Category("体验标记"), Attachable(typeof(SampleMarkerTrack)), ActionSequenceEditor.Color(1, 0.7f, 0.25f)]
    public sealed class FeatureSampleMarker : PointClip
    {
        /// <summary>向用户显示的消息。</summary>
        [MenuName("消息")] public string Message = "新建标记";
        /// <summary>点标记所携带的事件编号。</summary>
        [MenuName("事件编号")] public int EventCode;
        /// <summary>保存在样例中的备注。</summary>
        [MenuName("备注")] public string Notes = "点事件长度为零，只显示状态，不触发游戏逻辑";
        /// <summary>节点配置是否有效。</summary>
        public override bool IsValid => true;
        /// <summary>对节点内容的简短说明。</summary>
        public override string Info => Message;
    }

    /// <summary>Length 是片段在时间轴上占用的秒数；Period 是源内容循环一次的秒数，两者不必相等。</summary>
    [Serializable, Name("体验循环片段"), Category("体验循环"), Attachable(typeof(SampleLoopTrack)), ActionSequenceEditor.Color(0.45f, 0.85f, 0.5f)]
    public sealed class FeatureSampleLoop : CrossBlendClip, ISubClipContainable
    {
        /// <summary>描述当前样例的标题。</summary>
        [MenuName("标题")] public string Caption = "循环片段";
        /// <summary>循环样例每轮的时长（秒）。</summary>
        [MenuName("源片段周期（秒）")] public float Period = 0.75f;
        /// <summary>子片段的播放速度倍率。</summary>
        [MenuName("播放速度")] public float Speed = 1;
        /// <summary>样例的位置或时间偏移。</summary>
        [MenuName("源片段偏移")] public float Offset;
        /// <summary>子片段相对父片段起点的时间偏移。</summary>
        public float SubClipOffset { get => Offset; set => Offset = value; }
        /// <summary>子片段的播放倍率。</summary>
        public float SubClipSpeed => Mathf.Max(0.01f, Speed);
        /// <summary>一轮子片段的时长（秒）。</summary>
        public float SubClipLength => Mathf.Max(0.01f, Period);
        /// <summary>时间轴上的时长（秒）。</summary>
        public override float Length { get => length; set => length = Mathf.Max(0.01f, value); }
        /// <summary>节点配置是否有效。</summary>
        public override bool IsValid => Period > 0 && Speed > 0;
        /// <summary>对节点内容的简短说明。</summary>
        public override string Info => Caption;
    }
}
