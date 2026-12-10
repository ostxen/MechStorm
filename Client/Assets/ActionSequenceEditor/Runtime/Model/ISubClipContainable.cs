namespace ActionSequenceEditor
{
    /// <summary>描述片段内部循环的偏移、速度和周期。</summary>
    public interface ISubClipContainable : IDirectable
    {
        /// <summary>子片段相对父片段起点的时间偏移。</summary>
        float SubClipOffset { get; set; }
        
        /// <summary>子片段的播放倍率。</summary>
        float SubClipSpeed { get; }
        
        /// <summary>一轮子片段的时长（秒）。</summary>
        float SubClipLength { get; }
    }
}