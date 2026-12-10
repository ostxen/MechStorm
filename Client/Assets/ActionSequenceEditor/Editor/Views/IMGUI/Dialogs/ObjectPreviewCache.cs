using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ActionSequenceEditor.Views.IMGUI
{
    /// <summary>拥有一次对象预览创建的Editor，能力检查失败或抛错时也必须归还。</summary>
    internal sealed class ObjectPreviewEditor : IDisposable
    {
        /// <summary>用于展示对象预览的编辑器。</summary>
        private Editor editor;
        /// <summary>初始化 ObjectPreviewEditor 所需的状态。</summary>
        private ObjectPreviewEditor() { }
        /// <summary>显示给用户的名称。</summary>
        public string name => editor.target.name;
        /// <summary>资源是否提供可绘制的预览。</summary>
        public bool HasPreviewGUI() => editor.HasPreviewGUI();
        /// <summary>绘制预览相关设置。</summary>
        public void OnPreviewSettings() => editor.OnPreviewSettings();
        /// <summary>绘制支持交互的资源预览。</summary>
        public void OnInteractivePreviewGUI(Rect rect, GUIStyle background) => editor.OnInteractivePreviewGUI(rect, background);
        /// <summary>取得选中资源的说明文字。</summary>
        public string GetInfoString() => editor.GetInfoString();

        /// <summary>为目标创建预览编辑器。</summary>
        public static ObjectPreviewEditor Make(Object target)
        {
            var preview = new ObjectPreviewEditor();
            try
            {
                preview.editor = Editor.CreateEditor(target);
                if (preview.editor != null && preview.editor.HasPreviewGUI()) return preview;
                preview.Dispose();
                return null;
            }
            catch
            {
                // 缓存接管前的失败仍由创建者释放，不销毁传入的用户资源。
                preview.Dispose();
                throw;
            }
        }
        /// <summary>解除绑定并释放本实例持有的资源。</summary>
        public void Dispose()
        {
            var owned = editor;
            editor = null;
            if (owned != null) Object.DestroyImmediate(owned);
        }
    }

    /// <summary>选择器逐窗拥有预览缓存；每个绘制周期回收未使用的Editor，关闭时全部释放。</summary>
    internal sealed class ObjectPreviewCache : IDisposable
    {
        /// <summary>按资源复用的预览编辑器。</summary>
        private readonly Dictionary<Object, ObjectPreviewEditor> editors = new Dictionary<Object, ObjectPreviewEditor>();
        /// <summary>本轮绘制用到的缓存项。</summary>
        private readonly HashSet<Object> used = new HashSet<Object>();

        /// <summary>取得指定资源对应的预览。</summary>
        public ObjectPreviewEditor this[Object target]
        {
            get
            {
                if (!editors.TryGetValue(target, out var preview))
                {
                    preview = ObjectPreviewEditor.Make(target);
                    editors.Add(target, preview);
                }
                used.Add(target);
                return preview;
            }
        }
        /// <summary>释放本轮未使用的预览编辑器。</summary>
        public void CleanupUntouchedEditors()
        {
            foreach (var target in editors.Keys.Where(target => !used.Contains(target)).ToArray())
            {
                var preview = editors[target];
                editors.Remove(target);
                preview?.Dispose();
            }
            used.Clear();
        }
        /// <summary>解除绑定并释放本实例持有的资源。</summary>
        public void Dispose()
        {
            used.Clear();
            CleanupUntouchedEditors();
        }
    }
}
