using ActionSequenceEditor.Model;

namespace ActionSequenceEditor
{
    /// <summary>提供时间图根节点的范围、结构校验与派生时长更新。</summary>
    public interface IDirector : IData
    {
        /// <summary>时间轴上的时长（秒）。</summary>
        float Length { get; }

        /// <summary>播放区间起点（秒）。</summary>
        public float RangeMin { get; set; }
        /// <summary>播放区间终点（秒）。</summary>
        public float RangeMax { get; set; }

        /// <summary>从序列移除指定分组。</summary>
        void DeleteGroup(ActionGroup group);

        /// <summary>根据现有节点更新时间边界。</summary>
        void UpdateMaxTime();
        /// <summary>校验当前对象并恢复必要的关联。</summary>
        void Validate();
    }
}