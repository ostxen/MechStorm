using ActionSequenceEditor.Model;
using System;
using UnityEngine;

namespace ActionSequenceEditor.Samples
{
    /// <summary>综合样例预置分组、轨道和片段，用于练习时序编辑与预览。</summary>
    [Serializable]
    [Name("综合样例（预置轨道）")]
    [Description("功能样例。创建后已有分组、轨道、点事件、区间和内循环。")]
    public sealed class SampleSequence : ActionSequence
    {
        /// <summary>保存在样例中的备注。</summary>
        [MenuName("样例说明")] public string Notes = "选择片段查看属性，拖动时间轴或片段边缘；顶部按钮打开状态预览。修改后可保存与撤销。";
        /// <summary>用于识别过期状态的版本。</summary>
        [MenuName("版本")] public int Version = 1;
        /// <summary>预览窗口使用的背景色。</summary>
        [MenuName("预览背景")] public Color Background = new Color(0.15f, 0.18f, 0.22f);

        /// <summary>初始化 SampleSequence 所需的状态。</summary>
        public SampleSequence()
        {
            var main = new SampleGroup { Name = "01 基础编辑：拖动、伸缩、渐变" };
            var intervals = new SampleIntervalTrack { Name = "区间与渐入渐出" };
            intervals.Clips.Add(new FeatureSampleInterval { Name = "准备", Caption = "准备", StartTime = 0.25f, Length = 1.5f, BlendIn = 0.25f, BlendOut = 0.25f });
            intervals.Clips.Add(new FeatureSampleInterval { Name = "主体", Caption = "主体", StartTime = 2, Length = 2, BlendIn = 0.4f, BlendOut = 0.4f, Tint = new Color(0.3f, 0.8f, 0.5f), Offset = new Vector3(2, 1, 0) });
            intervals.Clips.Add(new FeatureSampleInterval { Name = "收尾", Caption = "收尾", StartTime = 4.5f, Length = 1.5f, BlendIn = 0.2f, BlendOut = 0.5f });
            // A 的末尾与 B 的开头故意重叠 0.5 秒，与两段的渐出、渐入时长一致。
            var blend = new SampleIntervalTrack { Name = "同类片段交叉混合" };
            blend.Clips.Add(new FeatureSampleInterval { Name = "混合 A", Caption = "混合 A", StartTime = 1, Length = 2.5f, BlendOut = 0.5f });
            blend.Clips.Add(new FeatureSampleInterval { Name = "混合 B", Caption = "混合 B", StartTime = 3, Length = 2, BlendIn = 0.5f });
            var markers = new SampleMarkerTrack { Name = "点事件：右键新增" };
            markers.Clips.Add(new FeatureSampleMarker { Name = "开始标记", StartTime = 0.5f, Message = "开始" });
            markers.Clips.Add(new FeatureSampleMarker { Name = "中间标记", StartTime = 2.5f, Message = "中间", EventCode = 1 });
            markers.Clips.Add(new FeatureSampleMarker { Name = "结束标记", StartTime = 6, Message = "结束", EventCode = 2 });
            main.Tracks.Add(intervals); main.Tracks.Add(blend); main.Tracks.Add(markers);

            var extended = new SampleGroup { Name = "02 内循环、属性与资源路径" };
            var loops = new SampleLoopTrack { Name = "内循环：右键匹配长度" };
            loops.Clips.Add(new FeatureSampleLoop { Name = "三次循环", Caption = "周期 0.75 秒 × 3", StartTime = 0.5f, Length = 2.25f });
            loops.Clips.Add(new FeatureSampleLoop { Name = "倍速循环", Caption = "2 倍速", StartTime = 3, Length = 1.5f, Speed = 2 });
            var properties = new SampleIntervalTrack { Name = "Inspector 常用字段" };
            properties.Clips.Add(new FeatureSampleInterval { Name = "属性练习", Caption = "修改 Inspector 字段", StartTime = 1, Length = 4, Mode = 1, Gain = 0.8f });
            extended.Tracks.Add(loops); extended.Tracks.Add(properties);

            var states = new SampleGroup { Name = "03 折叠与锁定：右键解锁" };
            var locked = new SampleIntervalTrack { Name = "锁定轨道", IsLocked = true };
            locked.Clips.Add(new FeatureSampleInterval { Name = "锁定区间", Caption = "解锁后可拖动", StartTime = 1, Length = 2 });
            var inactive = new SampleMarkerTrack { Name = "未激活轨道", IsActive = false };
            inactive.Clips.Add(new FeatureSampleMarker { Name = "未激活点", StartTime = 4, Message = "激活轨道后参与状态显示" });
            states.Tracks.Add(locked); states.Tracks.Add(inactive);
            AddRootContainer(main); AddRootContainer(extended); AddRootContainer(states);
            Init(); RangeMin = 0; RangeMax = 6;
        }
    }
}
