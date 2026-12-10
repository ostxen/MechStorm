using ActionSequenceEditor.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using ActionSequenceEditor.Presentation;
using ActionSequenceEditor.Presentation.Timeline;
using UnityEditor;
using ActionSequenceEditor.Application;

namespace ActionSequenceEditor.Composition
{
    /// <summary>逐窗装配Presenter，逐项注入编辑能力与共享播放头。</summary>
    public static class TimelineComposition
    {
        /// <summary>在时间轴上读取或定位播放头。</summary>
        private sealed class Playhead : ITimelinePlayhead
        {
            /// <summary>驱动序列预览的采样器。</summary>
            private readonly ISequenceSampler sampler;
            /// <summary>用驱动序列预览的采样器初始化 Playhead。</summary>
            public Playhead(ISequenceSampler sampler) { this.sampler = sampler; }
            /// <summary>时间轴位置（秒）。</summary>
            public float Time => sampler.CurrentTime;
            /// <summary>将播放头定位到指定时间。</summary>
            public void Seek(float time) => sampler.Sample(time);
        }
        /// <summary>提供可选节点类型的目录。</summary>
        private sealed class Catalog : ITimelineTypeCatalog
        {
            /// <summary>列出给定基类的可选派生类型。</summary>
            public IReadOnlyList<TimelineTypeChoice> DerivedFrom(Type baseType) => ActionSequenceEditorTypeCatalog.DerivedFrom(baseType)
                .Where(info => !info.type.IsAbstract).Select(info => new TimelineTypeChoice(info.type, info.name, info.category)).ToArray();
        }
        /// <summary>为操作提供所需的用户对话框。</summary>
        private sealed class Dialogs : ITimelineDialogs
        {
            /// <summary>用于向用户询问或选择的对话框。</summary>
            private readonly Views.IEditorDialogs dialogs;
            /// <summary>用用于向用户询问或选择的对话框初始化 Dialogs。</summary>
            public Dialogs(Views.IEditorDialogs dialogs) { this.dialogs = dialogs; }
            /// <summary>删除指定目标。</summary>
            public void Delete(string title, Action confirmed)
            { if (EditorUtility.DisplayDialog(title, title == EditorText.GroupDelete ? EditorText.GroupDeleteTips : EditorText.TrackDeleteTips, EditorText.TipsConfirm, EditorText.TipsCancel)) confirmed(); }
            /// <summary>修改显示名称。</summary>
            public void Rename(string initialName, Action<string> submit) => dialogs.Rename(initialName, submit);
        }
        /// <summary>创建调用方所需的实例。</summary>
        public static TimelinePresenter Create(SequenceSession session, SelectionState selection, StructureEditing structure,
            NodeEditing nodes, ClipboardEditing clipboardEditing, ClipEditing clips, ClipboardState clipboard, ISequenceSampler sampler,
            TimelineWorkspace workspace, ITimelineView view,
            Application.SettingsSession settings, SequencePresenter sequencePresenter, Views.IEditorDialogs dialogs)
        {
            var presenter = new TimelinePresenter(session, selection, structure, nodes, clipboardEditing,
                clips, workspace, new Playhead(sampler), () => settings.Current, view);
            presenter.Menus = new TimelineMenuPresenter(session, structure, nodes, clips, clipboardEditing, clipboard,
                selection, new Catalog(), new Dialogs(dialogs), Text, presenter.Reveal);
            presenter.HostAction += key =>
            {
                if (key == TimelineKey.Save) sequencePresenter.Invoke(SequenceIntent.Save);
                else if (key == TimelineKey.Undo) sequencePresenter.Invoke(SequenceIntent.Undo);
                else if (key == TimelineKey.Redo) sequencePresenter.Invoke(SequenceIntent.Redo);
            };
            return presenter;
        }
        /// <summary>供界面显示的文字。</summary>
        private static string Text(string key)
        {
            switch (key)
            {
                case "AddTrack": return EditorText.MenuAddTrack;
                case "PasteTrack": return EditorText.MenuPasteTrack;
                case "Rename": return EditorText.Rename;
                case "GroupDisable": return EditorText.GroupDisable;
                case "GroupLocked": return EditorText.GroupLocked;
                case "GroupDelete": return EditorText.GroupDelete;
                case "TrackDisable": return EditorText.TrackDisable;
                case "TrackLocked": return EditorText.TrackLocked;
                case "TrackCopy": return EditorText.TrackCopy;
                case "TrackReplica": return EditorText.TrackReplica;
                case "TrackDelete": return EditorText.TrackDelete;
                case "ClipCopy": return EditorText.ClipCopy;
                case "ClipCut": return EditorText.ClipCut;
                case "ClipPaste": return EditorText.ClipPaste;
                case "ClipDelete": return EditorText.ClipDelete;
                case "MatchPreviousLoop": return EditorText.MatchPreviousLoop;
                case "MatchClipLength": return EditorText.MatchClipLength;
                case "MatchNextLoop": return EditorText.MatchNextLoop;
                default: throw new ArgumentException("未知菜单文本：" + key);
            }
        }
    }
}
