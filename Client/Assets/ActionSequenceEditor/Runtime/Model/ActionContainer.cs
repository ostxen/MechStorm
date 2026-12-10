namespace ActionSequenceEditor.Model
{
    /// <summary>分组与轨道的结构容器基类；两者都可直接放入序列根列表。</summary>
    [System.Serializable]
    public abstract class ActionContainer
    {
        /// <summary>初始化 ActionContainer 所需的状态。</summary>
        internal ActionContainer() { }
    }
}
