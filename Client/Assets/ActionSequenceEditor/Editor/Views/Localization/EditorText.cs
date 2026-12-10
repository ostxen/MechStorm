using ActionSequenceEditor.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ActionSequenceEditor
{
    /// <summary>装配当前语言文案，仅在用户选择时保存语言偏好。</summary>
    public class EditorText
    {
        #region 静态

        /// <summary>可供用户切换的界面语言。</summary>
        public static readonly Dictionary<string, Type> AllLanguages = new Dictionary<string, Type>();
        /// <summary>当前生效的语言目录。</summary>
        private static string _lan;

        /// <summary>加载所选语言的文本目录。</summary>
        internal static void Load()
        {
            var lan = EditorPrefs.GetString("ActionSequenceEditor.Language", string.Empty);
            var types = TypeDiscovery.GetImplementationsOf(typeof(ILanguageCatalog));
            foreach (var t in types)
            {
                var nameAtt = (NameAttribute)t.GetCustomAttributes(typeof(NameAttribute), false).FirstOrDefault();
                var name = nameAtt != null ? nameAtt.name : TypeDisplayName.From(t);
                AllLanguages[name] = t;
                if (string.IsNullOrEmpty(lan) && t == typeof(ChineseSimplifiedText))
                {
                    lan = name;
                }
            }

            _lan = lan;
            ChangeLanguage();
        }

        /// <summary>当前使用的界面语言。</summary>
        public static string Language => _lan;

        /// <summary>设置界面使用的语言。</summary>
        internal static void SetLanguage(string key)
        {
            if (AllLanguages.TryGetValue(key, out var type))
            {
                _lan = key;
                EditorPrefs.SetString("ActionSequenceEditor.Language", key);
                ChangeLanguage();
            }
        }

        /// <summary>切换到所选语言目录。</summary>
        private static void ChangeLanguage()
        {
            if (!AllLanguages.TryGetValue(_lan, out var type)) return;
            var properties = type.GetProperties();
            foreach (var property in properties)
            {
                Debug.Log($"property = {property.Name}");
            }

            var fields = type.GetFields();
            Dictionary<string, string> dictionary = new Dictionary<string, string>();
            foreach (var field in fields)
            {
                dictionary[field.Name] = field.GetValue(null).ToString();
            }

            var defType = typeof(EditorText);
            var defFields = defType.GetFields();
            foreach (var field in defFields)
            {
                var name = field.Name;
                if (dictionary.TryGetValue(name, out var value))
                {
                    field.SetValue(null, value);
                }
            }
        }

        #endregion

        
        /// <summary>界面文案：综合样例（预置轨道）。</summary>
        public static string FeatureSample = "综合样例（预置轨道）";
        /// <summary>界面文案：新建资源，或打开已有资源开始编辑。</summary>
        public static string WelcomeHint = "新建资源，或打开已有资源开始编辑。";
        /// <summary>界面文案：选择片段可查看属性，拖动边缘可调整长度。</summary>
        public static string WelcomeHelp = "选择片段可查看属性，拖动边缘可调整长度。";
        /// <summary>界面文案：仅创建新文件，不覆盖已有资源。</summary>
        public static string CreateSafety = "仅创建新文件，不覆盖已有资源。创建后在发起界面打开。";
        /// <summary>界面文案：没有可创建的资源类型，请确认业务扩展已编译。</summary>
        public static string NoResourceTypes = "没有可创建的资源类型，请确认业务扩展已编译。";
        /// <summary>界面文案：请输入有效资源名称，不要包含路径。</summary>
        public static string InvalidResourceName = "请输入有效资源名称，不要包含路径。";
        /// <summary>界面文案：选择新文件路径，不会覆盖已有资源。</summary>
        public static string NewPathHint = "选择新文件路径，不会覆盖已有资源。";
        /// <summary>界面文案：资源类型。</summary>
        public static string CreateConfirmation = "资源类型：{0}\n新文件：{1}\n仅创建此文件并在发起界面打开，不覆盖已有资源。";
        /// <summary>界面文案：另存为…。</summary>
        public static string SaveAs = "另存为…";
        /// <summary>界面文案：导出。</summary>
        public static string Export = "导出";
        /// <summary>界面文案：文件格式。</summary>
        public static string FileFormat = "文件格式";
        /// <summary>界面文案：导出独立副本，不改变当前来源或未保存的修改。</summary>
        public static string ExportHint = "导出独立副本，不改变当前来源或未保存的修改。仅创建新文件。";
        /// <summary>界面文案：没有已实现的导出格式。</summary>
        public static string NoExportFormats = "没有已实现的导出格式。";
        /// <summary>界面文案：保存（右键：另存为、导出）。</summary>
        public static string SaveMenuHint = "保存（右键：另存为、导出）";
        /// <summary>界面文案：未保存的修改。</summary>
        public static string UnsavedChanges = "未保存的修改";
        /// <summary>界面文案：切换前是否保存当前资源？。</summary>
        public static string SaveBeforeSwitch = "切换前是否保存当前资源？";
        /// <summary>界面文案：放弃。</summary>
        public static string Discard = "放弃";
        /// <summary>界面文案：没有打开的资源。</summary>
        public static string NoSequence = "没有打开的资源。";
        /// <summary>界面文案：请先完成或取消当前编辑，再保存。</summary>
        public static string FinishEditBeforeSave = "请先完成或取消当前编辑，再保存。";
        /// <summary>界面文案：请先完成或取消当前编辑，再导出。</summary>
        public static string FinishEditBeforeExport = "请先完成或取消当前编辑，再导出。";
        /// <summary>界面文案：文件格式不支持导出。</summary>
        public static string UnsupportedExport = "文件格式不支持导出。";
        /// <summary>界面文案：导出目标不能是当前源文件，请选择新文件名。</summary>
        public static string ExportSourceTarget = "导出目标不能是当前源文件，请选择新文件名。";
        /// <summary>界面文案：导出读回内容不一致，未提交文件。</summary>
        public static string ExportReadbackFailed = "导出读回内容不一致，未提交文件。";
        /// <summary>界面文案：样例状态预览。</summary>
        public static string PreviewTitle = "样例状态预览";
        /// <summary>界面文案：跟随播放头显示状态。</summary>
        public static string PreviewHint = "跟随播放头显示状态。不会创建场景对象，不播放音频，不执行战斗逻辑。";
        /// <summary>界面文案：请先新建或打开“综合样例（预置轨道）”。</summary>
        public static string OpenSampleFirst = "请先新建或打开“综合样例（预置轨道）”。";
        /// <summary>界面文案：播放头。</summary>
        public static string Playhead = "播放头";
        /// <summary>界面文案：当前区间。</summary>
        public static string CurrentIntervals = "当前区间";
        /// <summary>界面文案：当前循环。</summary>
        public static string CurrentLoops = "当前循环";
        /// <summary>界面文案：播放头之前的标记（状态，不是触发记录）。</summary>
        public static string PreviousMarkers = "播放头之前的标记（状态，不是触发记录）";
        /// <summary>界面文案：进度 {0} · 偏移 {1}。</summary>
        public static string PreviewInterval = "进度 {0} · 偏移 {1}";
        /// <summary>界面文案：第 {0} 次 · 相位 {1}。</summary>
        public static string PreviewLoop = "第 {0} 次 · 相位 {1}";

        /// <summary>界面文案：ActionSequenceEditor。</summary>
        public static string Title = "行为时间轴编辑器";
        /// <summary>界面文案：新建序列。</summary>
        public static string CreateSequence = "新建序列";
        /// <summary>界面文案：打开序列。</summary>
        public static string OpenSequence = "打开序列";
        /// <summary>界面文案：从文件打开…。</summary>
        public static string BrowseSequence = "从文件打开…";
        /// <summary>界面文案：请选择本工程 Assets 目录下的 JSON 文件。</summary>
        public static string NewPathScope = "请选择本工程 Assets 目录下的 JSON 文件。";
        /// <summary>界面文案：暂无动作序列。</summary>
        public static string NoIndexedSequence = "暂无动作序列";
        /// <summary>界面文案：没有匹配的序列。</summary>
        public static string NoMatchingSequence = "没有匹配的序列";
        /// <summary>界面文案：这不是受支持的动作序列。</summary>
        public static string InvalidSequence = "这不是受支持的动作序列。";
        /// <summary>界面文案：设置。</summary>
        public static string Settings = "设置";


        /// <summary>界面文案：资源类型。</summary>
        public static string CreationTypeLabel = "资源类型";
        /// <summary>界面文案：序列名称。</summary>
        public static string CreationNameLabel = "序列名称";
        /// <summary>界面文案：资源名称。</summary>
        public static string CreateAssetFileName = "资源名称";
        /// <summary>界面文案：创建并打开。</summary>
        public static string CreateAssetConfirm = "创建并打开";
        /// <summary>界面文案：重置。</summary>
        public static string CreateAssetReset = "重置";
        /// <summary>界面文案：名称不能为空。</summary>
        public static string CreateAssetTipsNameNull = "名称不能为空";
        /// <summary>界面文案：已存在同名时间轴。</summary>
        public static string CreateAssetTipsRepetitive = "已存在同名时间轴";


        /// <summary>界面文案：编辑器首选项。</summary>
        public static string SettingsTitle = "编辑器首选项";
        /// <summary>界面文案：时间步长模式。</summary>
        public static string SettingsTimeStepMode = "时间步长模式";
        /// <summary>界面文案：时间步长。</summary>
        public static string SettingsSnapInterval = "时间步长";
        /// <summary>界面文案：帧率。</summary>
        public static string SettingsFrameRate = "帧率";
        /// <summary>界面文案：剪辑吸附。</summary>
        public static string SettingsMagnetSnapping = "剪辑吸附";
        /// <summary>界面文案：是否开启剪辑自动吸附前后其他剪辑。</summary>
        public static string SettingsMagnetSnappingTooltip = "是否开启剪辑自动吸附前后其他剪辑";
        /// <summary>界面文案：滚轮缩放。</summary>
        public static string SettingsScrollWheelZooms = "滚轮缩放";
        /// <summary>界面文案：是否开启滚轮缩放时间轴区域。</summary>
        public static string SettingsScrollWheelZoomsTooltip = "是否开启滚轮缩放时间轴区域";
        /// <summary>界面文案：配置保存地址。</summary>
        public static string SettingsSavePath = "配置保存地址";
        /// <summary>界面文案：创建和选择时的默认地址。</summary>
        public static string SettingsSavePathTooltip = "创建和选择时的默认地址";
        /// <summary>界面文案：自动保存时间。</summary>
        public static string SettingsAutoSaveInterval = "自动保存时间";
        /// <summary>界面文案：定时自动保存操作的间隔时间。</summary>
        public static string SettingsAutoSaveIntervalTooltip = "定时自动保存操作的间隔时间";


        /// <summary>界面文案：选择。</summary>
        public static string Select = "选择";
        /// <summary>界面文案：选择文件。</summary>
        public static string SelectFile = "选择文件";
        /// <summary>界面文案：选择文件夹。</summary>
        public static string SelectFolder = "选择文件夹";
        /// <summary>界面文案：提示。</summary>
        public static string TipsTitle = "提示";
        /// <summary>界面文案：确定。</summary>
        public static string TipsConfirm = "确定";
        /// <summary>界面文案：取消。</summary>
        public static string TipsCancel = "取消";
        /// <summary>界面文案：编译中。</summary>
        public static string CompilingTips = "编译中\n...请稍后...";
        /// <summary>界面文案：禁用。</summary>
        public static string Disable = "禁用";
        /// <summary>界面文案：锁定。</summary>
        public static string Locked = "锁定";
        /// <summary>界面文案：保存。</summary>
        public static string Save = "保存";
        /// <summary>界面文案：重命名。</summary>
        public static string Rename = "重命名";

        /// <summary>界面文案：最后保存时间。</summary>
        public static string ToolBarLastSaveTime = "最后保存时间：{0}";
        /// <summary>界面文案：选中：[{0}]。</summary>
        public static string ToolBarSelectAsset = "选中：[{0}]";
        /// <summary>界面文案：打开首选项界面。</summary>
        public static string OpenSettingsTooltip = "打开首选项界面";
        /// <summary>界面文案：打开资源。</summary>
        public static string OpenSequenceTooltip = "打开资源";
        /// <summary>界面文案：开启剪辑磁性吸附。</summary>
        public static string OpenMagnetSnappingTips = "开启剪辑磁性吸附";
        /// <summary>界面文案：新建资源。</summary>
        public static string NewAssetTips = "新建资源";
        /// <summary>界面文案：返回主菜单。</summary>
        public static string BackMenuTips = "返回主菜单";
        /// <summary>界面文案：循环播放。</summary>
        public static string PlayLoopTips = "循环播放";
        /// <summary>界面文案：跳转结尾处。</summary>
        public static string PlayForwardTips = "跳转结尾处";
        /// <summary>界面文案：跳转下一帧。</summary>
        public static string StepForwardTips = "跳转下一帧";
        /// <summary>界面文案：循环播放指定范围。</summary>
        public static string RangePlaybackTips = "循环播放指定范围";
        /// <summary>界面文案：点击暂停。</summary>
        public static string PauseTips = "点击暂停";
        /// <summary>界面文案：点击播放。</summary>
        public static string PlayTips = "点击播放";
        /// <summary>界面文案：点击停止播放。</summary>
        public static string StopTips = "点击停止播放";
        /// <summary>界面文案：跳转上一帧。</summary>
        public static string StepBackwardTips = "跳转上一帧";

        /// <summary>界面文案：跳转到开始处。</summary>
        public static string FirstFrame = "跳转到开始处";
        

        /// <summary>界面文案：添加轨道。</summary>
        public static string MenuAddTrack = "添加轨道";
        /// <summary>界面文案：粘贴轨道。</summary>
        public static string MenuPasteTrack = "粘贴轨道";
        /// <summary>界面文案：添加组。</summary>
        public static string GroupAdd = "添加组";
        /// <summary>界面文案：禁用组。</summary>
        public static string GroupDisable = "禁用组";
        /// <summary>界面文案：锁定组。</summary>
        public static string GroupLocked = "锁定组";
        /// <summary>界面文案：复制组。</summary>
        public static string GroupReplica = "复制组";
        /// <summary>界面文案：删除组。</summary>
        public static string GroupDelete = "删除组";
        /// <summary>界面文案：确定删除组吗?。</summary>
        public static string GroupDeleteTips = "确定删除组吗?";
        

        /// <summary>界面文案：禁用轨道。</summary>
        public static string TrackDisable = "禁用轨道";
        /// <summary>界面文案：锁定轨道。</summary>
        public static string TrackLocked = "锁定轨道";
        /// <summary>界面文案：拷贝轨道。</summary>
        public static string TrackCopy = "拷贝轨道";
        /// <summary>界面文案：复制轨道。</summary>
        public static string TrackReplica = "复制轨道";
        /// <summary>界面文案：删除轨道。</summary>
        public static string TrackDelete = "删除轨道";
        /// <summary>界面文案：确定删除改轨道吗?。</summary>
        public static string TrackDeleteTips = "确定删除改轨道吗?";

        /// <summary>界面文案：拷贝。</summary>
        public static string ClipCopy = "拷贝";
        /// <summary>界面文案：剪切。</summary>
        public static string ClipCut = "剪切";
        /// <summary>界面文案：删除。</summary>
        public static string ClipDelete = "删除";
        /// <summary>界面文案：匹配长度。</summary>
        public static string MatchClipLength = "匹配长度";
        /// <summary>界面文案：匹配上个循环。</summary>
        public static string MatchPreviousLoop = "匹配上个循环";
        /// <summary>界面文案：匹配下个循环。</summary>
        public static string MatchNextLoop = "匹配下个循环";
        /// <summary>界面文案：粘贴 ({0})。</summary>
        public static string ClipPaste = "粘贴 ({0})";

        /// <summary>界面文案：当前没有选中的时间轴对象。</summary>
        public static string NoSelection = "当前没有选中的时间轴对象。";
        /// <summary>界面文案：{0} 基础信息。</summary>
        public static string InsBaseInfo = "{0} 基础信息";
        /// <summary>界面文案：剪辑超出有效范围。</summary>
        public static string OverflowInvalid = "剪辑超出有效范围";
        /// <summary>界面文案：剪辑结束时间超出有效范围。</summary>
        public static string EndTimeOverflowInvalid = "剪辑结束时间超出有效范围";
        /// <summary>界面文案：剪辑开始时间超出可播放范围。</summary>
        public static string StartTimeOverflowInvalid = "剪辑开始时间超出可播放范围";
    }
}