using ActionSequenceEditor.Presentation;

namespace ActionSequenceEditor
{
    /// <summary>两套属性控件共用当前语言的诊断文案，不互相依赖具体视图。</summary>
    public static class PropertyWarningText
    {
        /// <summary>将片段时序问题转换为当前语言的说明。</summary>
        public static string Warning(ClipPropertyWarning warning) => warning == ClipPropertyWarning.Outside ? EditorText.OverflowInvalid
            : warning == ClipPropertyWarning.EndAfterParent ? EditorText.EndTimeOverflowInvalid
            : warning == ClipPropertyWarning.StartBeforeParent ? EditorText.StartTimeOverflowInvalid : null;
    }
}
