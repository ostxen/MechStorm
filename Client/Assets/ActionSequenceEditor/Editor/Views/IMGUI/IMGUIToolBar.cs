namespace ActionSequenceEditor
{
    /// <summary>IMGUI 工具栏只声明即时绘制，不混入Toolkit控件构建。</summary>
    public abstract class IMGUIToolBar
    {
        /// <summary>绘制当前 IMGUI 界面并处理输入。</summary>
        public abstract void OnGUI(SequenceViewContext context);
    }
}