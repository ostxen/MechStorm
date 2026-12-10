namespace ActionSequenceEditor
{
    /// <summary>提供编辑器使用的英文界面文案。</summary>
    [Name("English")]
    public class EnglishText : ILanguageCatalog
    {
        
        /// <summary>界面文案：重命名。</summary>
        public static string Rename = "Rename";
        /// <summary>界面文案：跳转到开始处。</summary>
        public static string FirstFrame = "Go to start";
        /// <summary>界面文案：功能体验样例（预置轨道）。</summary>
        public static string FeatureSample = "Comprehensive sample (preset tracks)";
        /// <summary>界面文案：新建资源，或打开已有资源开始编辑。</summary>
        public static string WelcomeHint = "Create a resource or open an existing one to start editing.";
        /// <summary>界面文案：选择片段可查看属性，拖动边缘可调整长度。</summary>
        public static string WelcomeHelp = "Select a clip to inspect properties. Drag its edges to resize.";
        /// <summary>界面文案：仅创建新文件，不覆盖已有资源。</summary>
        public static string CreateSafety = "Creates a new file only, without overwriting resources. Opens in the initiating view.";
        /// <summary>界面文案：没有可创建的资源类型，请确认业务扩展已编译。</summary>
        public static string NoResourceTypes = "No resource types are available. Check that business extensions compile.";
        /// <summary>界面文案：请输入有效资源名称，不要包含路径。</summary>
        public static string InvalidResourceName = "Enter a valid resource name without a path.";
        /// <summary>界面文案：选择新文件路径，不会覆盖已有资源。</summary>
        public static string NewPathHint = "Choose a new file path. Existing resources will not be overwritten.";
        /// <summary>界面文案：资源类型。</summary>
        public static string CreateConfirmation = "Resource type: {0}\nNew file: {1}\nCreates only this file and opens it in the initiating view. No overwrites.";
        /// <summary>界面文案：另存为…。</summary>
        public static string SaveAs = "Save as…";
        /// <summary>界面文案：导出。</summary>
        public static string Export = "Export";
        /// <summary>界面文案：文件格式。</summary>
        public static string FileFormat = "File format";
        /// <summary>界面文案：导出独立副本，不改变当前来源或未保存的修改。</summary>
        public static string ExportHint = "Exports an independent copy without changing the source or unsaved changes. Creates a new file only.";
        /// <summary>界面文案：没有已实现的导出格式。</summary>
        public static string NoExportFormats = "No export formats are available.";
        /// <summary>界面文案：保存（右键：另存为、导出）。</summary>
        public static string SaveMenuHint = "Save (right-click: Save as, Export)";
        /// <summary>界面文案：未保存的修改。</summary>
        public static string UnsavedChanges = "Unsaved changes";
        /// <summary>界面文案：切换前是否保存当前资源？。</summary>
        public static string SaveBeforeSwitch = "Save the current resource before switching?";
        /// <summary>界面文案：放弃。</summary>
        public static string Discard = "Discard";
        /// <summary>界面文案：没有打开的资源。</summary>
        public static string NoSequence = "No resource is open.";
        /// <summary>界面文案：请先完成或取消当前编辑，再保存。</summary>
        public static string FinishEditBeforeSave = "Finish or cancel the current edit before saving.";
        /// <summary>界面文案：请先完成或取消当前编辑，再导出。</summary>
        public static string FinishEditBeforeExport = "Finish or cancel the current edit before exporting.";
        /// <summary>界面文案：文件格式不支持导出。</summary>
        public static string UnsupportedExport = "This file format does not support export.";
        /// <summary>界面文案：导出目标不能是当前源文件，请选择新文件名。</summary>
        public static string ExportSourceTarget = "The export target cannot be the source file. Choose a new file name.";
        /// <summary>界面文案：导出读回内容不一致，未提交文件。</summary>
        public static string ExportReadbackFailed = "Export readback differs. No file was committed.";
        /// <summary>界面文案：样例状态预览。</summary>
        public static string PreviewTitle = "Sample state preview";
        /// <summary>界面文案：跟随播放头显示状态。</summary>
        public static string PreviewHint = "Shows state at the playhead. Creates no scene objects and plays no audio or combat logic.";
        /// <summary>界面文案：请先新建或打开“功能体验样例（预置轨道）”。</summary>
        public static string OpenSampleFirst = "Create or open the Comprehensive sample (preset tracks) first.";
        /// <summary>界面文案：播放头。</summary>
        public static string Playhead = "Playhead";
        /// <summary>界面文案：当前区间。</summary>
        public static string CurrentIntervals = "Active intervals";
        /// <summary>界面文案：当前循环。</summary>
        public static string CurrentLoops = "Active loops";
        /// <summary>界面文案：播放头之前的标记（状态，不是触发记录）。</summary>
        public static string PreviousMarkers = "Markers before the playhead (state, not trigger history)";
        /// <summary>界面文案：进度 {0} · 偏移 {1}。</summary>
        public static string PreviewInterval = "Progress {0} · Offset {1}";
        /// <summary>界面文案：第 {0} 次 · 相位 {1}。</summary>
        public static string PreviewLoop = "Loop {0} · Phase {1}";

        /// <summary>界面文案：ActionSequenceEditor。</summary>
        public static string Title = "ActionSequenceEditor";
        /// <summary>界面文案：新建序列。</summary>
        public static string CreateSequence = "New sequence";
        /// <summary>界面文案：打开序列。</summary>
        public static string OpenSequence = "Open sequence";
        /// <summary>界面文案：从文件打开…。</summary>
        public static string BrowseSequence = "Open from file…";
        /// <summary>界面文案：请选择本工程 Assets 目录下的 JSON 文件。</summary>
        public static string NewPathScope = "Select a JSON file under this project’s Assets folder.";
        /// <summary>界面文案：暂无动作序列。</summary>
        public static string NoIndexedSequence = "No action sequences yet.";
        /// <summary>界面文案：没有匹配的序列。</summary>
        public static string NoMatchingSequence = "No matching sequences.";
        /// <summary>界面文案：这不是受支持的动作序列。</summary>
        public static string InvalidSequence = "Not a supported action sequence.";
        /// <summary>界面文案：设置。</summary>
        public static string Settings = "Settings";

        /// <summary>界面文案：资源类型。</summary>
        public static string CreationTypeLabel = "Resource type";
        /// <summary>界面文案：序列名称。</summary>
        public static string CreationNameLabel = "Sequence name";
        /// <summary>界面文案：资源名称。</summary>
        public static string CreateAssetFileName = "Resource name";
        /// <summary>界面文案：创建并打开。</summary>
        public static string CreateAssetConfirm = "Create and open";
        /// <summary>界面文案：重置。</summary>
        public static string CreateAssetReset = "Reset";
        /// <summary>界面文案：名称不能为空。</summary>
        public static string CreateAssetTipsNameNull = "Name cannot be empty!";
        /// <summary>界面文案：已存在同名时间轴。</summary>
        public static string CreateAssetTipsRepetitive = "Duplicate name!";

        /// <summary>界面文案：编辑器首选项。</summary>
        public static string SettingsTitle = "Editor Preferences";
        /// <summary>界面文案：时间步长模式。</summary>
        public static string SettingsTimeStepMode = "Time Step Mode";
        /// <summary>界面文案：时间步长。</summary>
        public static string SettingsSnapInterval = "Snap Interval";
        /// <summary>界面文案：帧率。</summary>
        public static string SettingsFrameRate = "Frame Rate";
        /// <summary>界面文案：剪辑吸附。</summary>
        public static string SettingsMagnetSnapping = "Magnet Snapping";

        /// <summary>界面文案：是否开启剪辑自动吸附前后其他剪辑。</summary>
        public static string SettingsMagnetSnappingTooltip =
            "Turn on other clips before and after the clip is automatically attached";

        /// <summary>界面文案：滚轮缩放。</summary>
        public static string SettingsScrollWheelZooms = "Scroll Wheel Zooms";
        /// <summary>界面文案：是否开启滚轮缩放时间轴区域。</summary>
        public static string SettingsScrollWheelZoomsTooltip = "Turn on the scroll wheel to zoom the timeline area";
        /// <summary>界面文案：配置保存地址。</summary>
        public static string SettingsSavePath = "Asset save path";
        /// <summary>界面文案：创建和选择时的默认地址。</summary>
        public static string SettingsSavePathTooltip = "Default path on creation and selection";
        /// <summary>界面文案：自动保存时间。</summary>
        public static string SettingsAutoSaveInterval = "auto save time";
        /// <summary>界面文案：定时自动保存操作的间隔时间。</summary>
        public static string SettingsAutoSaveIntervalTooltip = "Auto save interval";


        /// <summary>界面文案：选择。</summary>
        public static string Select = "Select";
        /// <summary>界面文案：选择文件。</summary>
        public static string SelectFile = "Select File";
        /// <summary>界面文案：选择文件夹。</summary>
        public static string SelectFolder = "Select Folder";
        /// <summary>界面文案：提示。</summary>
        public static string TipsTitle = "Tips";
        /// <summary>界面文案：确定。</summary>
        public static string TipsConfirm = "Confirm";
        /// <summary>界面文案：取消。</summary>
        public static string TipsCancel = "Cancel";
        /// <summary>界面文案：编译中。</summary>
        public static string CompilingTips = "Compiling\n... please wait...";
        /// <summary>界面文案：禁用。</summary>
        public static string Disable = "Disable";
        /// <summary>界面文案：锁定。</summary>
        public static string Locked = "Locked";
        /// <summary>界面文案：保存。</summary>
        public static string Save = "Save";

        /// <summary>界面文案：最后保存时间。</summary>
        public static string ToolBarLastSaveTime = "Last save time：{0}";
        /// <summary>界面文案：选中：[{0}]。</summary>
        public static string ToolBarSelectAsset = "Select：[{0}]";
        /// <summary>界面文案：打开首选项界面。</summary>
        public static string OpenSettingsTooltip = "Open Preferences";
        /// <summary>界面文案：打开资源。</summary>
        public static string OpenSequenceTooltip = "Open resource";
        /// <summary>界面文案：开启剪辑磁性吸附。</summary>
        public static string OpenMagnetSnappingTips = "Open Magnet Snapping";
        /// <summary>界面文案：新建资源。</summary>
        public static string NewAssetTips = "New resource";
        /// <summary>界面文案：返回主菜单。</summary>
        public static string BackMenuTips = "Back menu";
        /// <summary>界面文案：循环播放。</summary>
        public static string PlayLoopTips = "Loop Play";
        /// <summary>界面文案：跳转结尾处。</summary>
        public static string PlayForwardTips = "Jump to the end";
        /// <summary>界面文案：跳转下一帧。</summary>
        public static string StepForwardTips = "Jump to next frame";
        /// <summary>界面文案：循环播放指定范围。</summary>
        public static string RangePlaybackTips = "Loop playback range";
        /// <summary>界面文案：点击暂停。</summary>
        public static string PauseTips = "Pause";
        /// <summary>界面文案：点击播放。</summary>
        public static string PlayTips = "Play";
        /// <summary>界面文案：点击停止播放。</summary>
        public static string StopTips = "Stop";
        /// <summary>界面文案：跳转上一帧。</summary>
        public static string StepBackwardTips = "Jump to previous frame";

        /// <summary>界面文案：添加轨道。</summary>
        public static string MenuAddTrack = "Add Track";
        /// <summary>界面文案：粘贴轨道。</summary>
        public static string MenuPasteTrack = "Paste Track";
        /// <summary>界面文案：添加组。</summary>
        public static string GroupAdd = "Add Group";
        /// <summary>界面文案：禁用组。</summary>
        public static string GroupDisable = "Disable Group";
        /// <summary>界面文案：锁定组。</summary>
        public static string GroupLocked = "Locked Group";
        /// <summary>界面文案：复制组。</summary>
        public static string GroupReplica = "Replica Group";
        /// <summary>界面文案：删除组。</summary>
        public static string GroupDelete = "Delete Group";
        /// <summary>界面文案：确定删除组吗?。</summary>
        public static string GroupDeleteTips = "confirm delete group?";

        /// <summary>界面文案：禁用轨道。</summary>
        public static string TrackDisable = "Disable Track";
        /// <summary>界面文案：锁定轨道。</summary>
        public static string TrackLocked = "Locked Track";
        /// <summary>界面文案：拷贝轨道。</summary>
        public static string TrackCopy = "Copy Track";
        /// <summary>界面文案：复制轨道。</summary>
        public static string TrackReplica = "Replica Track";
        /// <summary>界面文案：删除轨道。</summary>
        public static string TrackDelete = "Delete Track";
        /// <summary>界面文案：确定删除改轨道吗?。</summary>
        public static string TrackDeleteTips = "confirm delete track?";

        /// <summary>界面文案：拷贝。</summary>
        public static string ClipCopy = "Copy";
        /// <summary>界面文案：剪切。</summary>
        public static string ClipCut = "Cut";
        /// <summary>界面文案：删除。</summary>
        public static string ClipDelete = "Delete";
        /// <summary>界面文案：匹配长度。</summary>
        public static string MatchClipLength = "Match Clip Length";
        /// <summary>界面文案：匹配上个循环。</summary>
        public static string MatchPreviousLoop = "Match Previous Loop";
        /// <summary>界面文案：匹配下个循环。</summary>
        public static string MatchNextLoop = "Match Next Loop";
        /// <summary>界面文案：粘贴 ({0})。</summary>
        public static string ClipPaste = "Paste ({0})";

        /// <summary>界面文案：当前没有选中的时间轴对象。</summary>
        public static string NoSelection = "not selected asset。";
        /// <summary>界面文案：{0} 基础信息。</summary>
        public static string InsBaseInfo = "{0} base info";
        /// <summary>界面文案：剪辑超出有效范围。</summary>
        public static string OverflowInvalid = "Clip is outside of playable range";
        /// <summary>界面文案：剪辑结束时间超出有效范围。</summary>
        public static string EndTimeOverflowInvalid = "Clip end time is outside of playable range";
        /// <summary>界面文案：剪辑开始时间超出可播放范围。</summary>
        public static string StartTimeOverflowInvalid = "Clip start time is outside of playable range";
    }
}