using System;
using System.Collections.Generic;
using System.Linq;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Model;

namespace ActionSequenceEditor.Presentation
{
    /// <summary>菜单的可用性与动作来自同一应用用例，控件只展示描述。</summary>
    public sealed class TimelineMenuPresenter
    {
        /// <summary>当前编辑的序列会话。</summary>
        private readonly SequenceSession session;
        /// <summary>校验并修改序列层级的入口。</summary>
        private readonly StructureEditing structure;
        /// <summary>修改节点基本状态的服务。</summary>
        private readonly NodeEditing nodes;
        /// <summary>片段集合或其编辑入口。</summary>
        private readonly ClipEditing clips;
        /// <summary>会话共享的剪贴板。</summary>
        private readonly ClipboardEditing clipboard;
        /// <summary>已复制的节点信息。</summary>
        private readonly ClipboardState copied;
        /// <summary>当前选中的节点。</summary>
        private readonly SelectionState selection;
        /// <summary>提供可选类型或格式的目录。</summary>
        private readonly ITimelineTypeCatalog catalog;
        /// <summary>用于向用户询问或选择的对话框。</summary>
        private readonly ITimelineDialogs dialogs;
        /// <summary>显示内容或本地化文字来源。</summary>
        private readonly Func<string, string> text;
        /// <summary>将目标位置滚入视野的回调。</summary>
        private readonly Action<IDirectable> reveal;
        /// <summary>用当前编辑的序列会话和校验并修改序列层级的入口初始化 TimelineMenuPresenter。</summary>
        public TimelineMenuPresenter(SequenceSession session, StructureEditing structure, NodeEditing nodes, ClipEditing clips, ClipboardEditing clipboard, ClipboardState copied,
            SelectionState selection, ITimelineTypeCatalog catalog, ITimelineDialogs dialogs, Func<string, string> text, Action<IDirectable> reveal)
        { this.session = session; this.structure = structure; this.nodes = nodes; this.clips = clips; this.clipboard = clipboard; this.copied = copied;
            this.selection = selection; this.catalog = catalog; this.dialogs = dialogs; this.text = text; this.reveal = reveal; }

        /// <summary>可添加的分组或现有分组。</summary>
        public IReadOnlyList<TimelineMenuEntry> Groups() => Creation(session.Sequence, typeof(ActionTrack), 0, "")
            .Concat(Creation(session.Sequence, typeof(ActionGroup), 0, "")).ToArray();
        /// <summary>构建当前状态对应的内容。</summary>
        public IReadOnlyList<TimelineMenuEntry> Build(IDirectable item, bool header, float time)
        {
            var entries = new List<TimelineMenuEntry>();
            if (!structure.Contains(item)) return entries;
            void Entry(string key, Action invoke, bool enabled = true, bool check = false) => entries.Add(new TimelineMenuEntry(text(key), enabled, invoke, check));
            if (item is ActionGroup group)
            {
                entries.AddRange(Creation(group, typeof(ActionTrack), 0, text("AddTrack") + "/"));
                if (copied.Type != null && typeof(ActionTrack).IsAssignableFrom(copied.Type)) Entry("PasteTrack", () => clipboard.Paste(group), clipboard.CanPaste(group));
                Entry("GroupDisable", () => nodes.ToggleActive(group), !group.IsLocked, !group.IsActive);
                Entry("GroupLocked", () => nodes.ToggleLock(group), true, group.IsLocked);
                Entry("Rename", () => dialogs.Rename(group.Name, name => nodes.Rename(group, name)), !group.IsLocked);
                Entry("GroupDelete", () => dialogs.Delete(text("GroupDelete"), () => structure.Delete(group)), !group.IsLocked);
            }
            else if (item is ActionTrack track && header)
            {
                Entry("TrackDisable", () => nodes.ToggleActive(track), !track.IsLocked, !track.IsActive);
                Entry("TrackLocked", () => nodes.ToggleLock(track), track.Parent?.IsLocked != true, track.IsLocked);
                Entry("TrackCopy", () => clipboard.Copy(track));
                Entry("TrackReplica", () => clipboard.Duplicate(track), !track.IsLocked && !DirectableTypeInfo.For(track.GetType()).IsUnique);
                Entry("TrackDelete", () => dialogs.Delete(text("TrackDelete"), () => structure.Delete(track)), !track.IsLocked);
            }
            else if (item is ActionClip clip)
            {
                selection.Set(new[] { clip }, true);
                Entry("ClipCopy", () => clipboard.Copy(clip), !clip.IsLocked);
                Entry("ClipCut", () => clipboard.Copy(clip, true), !clip.IsLocked);
                if (clip is ISubClipContainable loop && loop.SubClipLength > 0)
                {
                    Entry("MatchPreviousLoop", () => clips.MatchLoopLength(clip, -1), !clip.IsLocked);
                    Entry("MatchClipLength", () => clips.MatchLoopLength(clip, 0), !clip.IsLocked);
                    Entry("MatchNextLoop", () => clips.MatchLoopLength(clip, 1), !clip.IsLocked);
                }
                Entry("ClipDelete", () => structure.Delete(clip), !clip.IsLocked);
            }
            else if (item is ActionTrack owner)
            {
                entries.AddRange(Creation(owner, typeof(ActionClip), time, ""));
                if (copied.Type != null && typeof(ActionClip).IsAssignableFrom(copied.Type))
                    entries.Add(new TimelineMenuEntry(string.Format(text("ClipPaste"), copied.Type.Name), clipboard.CanPaste(owner), () => clipboard.Paste(owner, time)));
            }
            return entries.AsReadOnly();
        }
        /// <summary>为所选类型生成创建菜单项。</summary>
        private IEnumerable<TimelineMenuEntry> Creation(object parent, Type baseType, float time, string prefix)
        {
            if (session.Sequence == null || parent == null) yield break;
            foreach (var choice in catalog.DerivedFrom(baseType))
            {
                var command = structure.CreateOperation(parent, choice.Type, time);
                // 不显示不适用的业务类型；当前锁定或唯一冲突则保留禁用项。
                if (!StructureRules.AllowsParent(choice.Type, parent.GetType())) continue;
                var enabled = command.CanExecute(out var reason);
                var name = choice.Name == "Default Group" ? "分组" : choice.Name;
                if (!enabled) name += "（" + (reason == "目标已存在唯一类型。" ? "已存在" : reason) + "）";
                yield return new TimelineMenuEntry(prefix + (string.IsNullOrEmpty(choice.Category) ? "" : choice.Category + "/") + name,
                    enabled, () =>
                    {
                        var created = structure.Create(parent, choice.Type, time);
                        selection.Set(new[] { created }, true);
                        reveal(created);
                    });
            }
        }
    }
}
