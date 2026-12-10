using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ActionSequenceEditor.Presentation;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ActionSequenceEditor.Views.UIToolkit
{
    /// <summary>两套宿主共用的序列选择器；只在确认打开时加载选中的文件。</summary>
    public sealed class SequencePickerWindow : DialogWindowBase
    {
        /// <summary>提供可选类型或格式的目录。</summary>
        private ISequenceDialogCatalog catalog;
        /// <summary>打开所选路径的回调。</summary>
        private Func<object, bool> open;
        /// <summary>已登记的序列路径。</summary>
        private string[] indexed;
        /// <summary>当前筛选后可见的候选项。</summary>
        private readonly List<string> visible = new List<string>();
        /// <summary>显示候选项的列表控件。</summary>
        private ListView list;
        /// <summary>无候选项时的提示控件。</summary>
        private Label empty;
        /// <summary>确认输入后调用的回调。</summary>
        private Button submit;

        /// <summary>为指定目标打开窗口。</summary>
        public static void ShowFor(ISequenceDialogCatalog catalog, Func<object, bool> open)
        {
            var window = CreateInstance<SequencePickerWindow>();
            window.catalog = catalog; window.open = open;
            window.titleContent = new GUIContent(EditorText.OpenSequence);
            window.minSize = new Vector2(360, 230);
            var size = new Vector2(460, 310);
            window.position = new Rect(EditorGUIUtility.GetMainWindowPosition().center - size / 2, size);
            window.ShowUtility();
        }
        /// <summary>构建窗口的 UI Toolkit 控件树。</summary>
        public void CreateGUI()
        {
            if (open == null) { LostBinding(); return; }
            Begin(EditorText.OpenSequence);
            indexed = catalog.DocumentPaths();
            var search = new ToolbarSearchField { name = "document-search" };
            search.style.alignSelf = Align.Stretch; rootVisualElement.Add(search);
            empty = new Label(); rootVisualElement.Add(empty);
            list = new ListView { name = "document-list", itemsSource = visible, fixedItemHeight = 38, selectionType = SelectionType.Single };
            list.style.flexGrow = 1; list.makeItem = MakeRow;
            list.bindItem = (row, i) =>
            {
                var path = visible[i]; row.Q<Label>("title").text = Path.GetFileNameWithoutExtension(path);
                row.Q<Label>("path").text = path; row.tooltip = path;
            };
            rootVisualElement.Add(list);
            rootVisualElement.Add(new Button(() => Run(Browse)) { text = EditorText.BrowseSequence, name = "document-browse" });
            Finish(EditorText.OpenSequence, OpenSelection);
            submit = rootVisualElement.Q<Button>("dialog-submit");
            list.selectionChanged += _ => submit.SetEnabled(list.selectedIndex >= 0);
            list.itemsChosen += _ => Run(OpenSelection);
            search.RegisterValueChangedCallback(evt => Filter(evt.newValue));
            search.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (visible.Count == 0) return;
                if (evt.keyCode == KeyCode.DownArrow || evt.keyCode == KeyCode.UpArrow)
                {
                    list.selectedIndex = Mathf.Clamp(list.selectedIndex + (evt.keyCode == KeyCode.DownArrow ? 1 : -1), 0, visible.Count - 1);
                    list.ScrollToItem(list.selectedIndex);
                }
                else if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter) Run(OpenSelection);
                else return;
                evt.StopPropagation(); evt.PreventDefault();
            }, TrickleDown.TrickleDown);
            Filter(""); search.schedule.Execute(search.Focus);
        }
        /// <summary>创建供列表复用的候选行。</summary>
        private static VisualElement MakeRow()
        {
            var row = new VisualElement(); row.style.paddingLeft = 6;
            var title = new Label { name = "title" }; title.style.unityFontStyleAndWeight = FontStyle.Bold;
            var path = new Label { name = "path" }; path.style.fontSize = 11; path.style.opacity = .7f;
            row.Add(title); row.Add(path); return row;
        }
        /// <summary>根据查询条件更新可见项。</summary>
        private void Filter(string query)
        {
            list.ClearSelection(); visible.Clear();
            visible.AddRange(indexed.Where(p => p.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0));
            list.Rebuild(); submit.SetEnabled(false);
            empty.text = indexed.Length == 0 ? EditorText.NoIndexedSequence : EditorText.NoMatchingSequence;
            empty.style.display = visible.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }
        /// <summary>浏览项目以选择文档路径。</summary>
        private void Browse()
        {
            var file = EditorUtility.OpenFilePanel(EditorText.BrowseSequence, UnityEngine.Application.dataPath, "json");
            if (string.IsNullOrEmpty(file)) return;
            var path = FileUtil.GetProjectRelativePath(file);
            if (!path.StartsWith("Assets/", StringComparison.Ordinal)) throw new InvalidOperationException(EditorText.NewPathScope);
            OpenPath(path);
        }
        /// <summary>打开当前选中的候选项。</summary>
        private void OpenSelection()
        {
            if (list.selectedItem is string path) OpenPath(path);
        }
        /// <summary>从指定路径打开并校验序列。</summary>
        private void OpenPath(string path)
        {
            if (!catalog.HasSupportedDocumentExtension(path)) throw new InvalidDataException(EditorText.InvalidSequence);
            if (open(AssetDatabase.LoadAssetAtPath<TextAsset>(path))) Close();
        }
    }
}
