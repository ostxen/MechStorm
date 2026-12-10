using System;
using ActionSequenceEditor.Application;
using ActionSequenceEditor.Composition;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ActionSequenceEditor
{
    /// <summary>组合根拥有唯一作者会话和Editor更新，窗口只在建立绑定时取得显式依赖。</summary>
    [InitializeOnLoad]
    public static class ActionSequenceEditorHost
    {
        /// <summary>装配共享编辑服务的入口。</summary>
        private static readonly EditorCompositionRoot composition = new (SequenceComposition.Create());
        /// <summary>已绑定的编辑器视图。</summary>
        private static readonly EditorViewRegistry views = new EditorViewRegistry();
        /// <summary>当前编辑器偏好设置。</summary>
        private static readonly SettingsSession settings = SettingsSessionComposition.Create();
        /// <summary>为一个窗口创建独立绑定。</summary>
        public static WindowBinding CreateBinding(object owner, Action repaint, Action changed)
            => composition.CreateBinding(owner, repaint, changed, views, settings);
        /// <summary>供属性面板使用的预览对象。</summary>
        private static InspectorSelectionTarget inspectorPreview;
        /// <summary>驱动共享编辑状态更新的对象。</summary>
        private static readonly EditorUpdateDriver driver;
        /// <summary>初始化 ActionSequenceEditorHost 所需的状态。</summary>
        static ActionSequenceEditorHost()
        {
            driver = composition.CreateDriver(views, settings, Debug.LogException);
            composition.ConnectInspector(ShowInspector);
            EditorApplication.update += UpdateSharedEditor;
            AssemblyReloadEvents.beforeAssemblyReload += BeforeReload;
            RestoreRecovery();
            EditorApplication.playModeStateChanged += _ => composition.StopPlayback();
            UnityEditor.SceneManagement.EditorSceneManager.activeSceneChangedInEditMode += (_,_) => composition.StopPlayback();
        }
        /// <summary>恢复失败保留快照；不能把损坏内容当空文档继续覆盖。</summary>
        private static void RestoreRecovery()
        {
            try
            {
                composition.RestoreRecovery();
            }
            catch (Exception error)
            {
                Debug.LogError("ActionSequenceEditor 文档恢复失败，恢复快照仍保留：" + error.Message);
            }
        }
        /// <summary>即使恢复编码失败也释放预览和选择代理，但不代替用户保存文件。</summary>
        private static void BeforeReload()
        {
            try { composition.DisconnectInspector(ShowInspector); composition.BeforeReload(); }
            finally
            {
                if (inspectorPreview != null) Object.DestroyImmediate(inspectorPreview);
            }
        }
        /// <summary>在 Inspector 中显示选中的节点。</summary>
        private static void ShowInspector()
        {
            if (inspectorPreview == null) 
                inspectorPreview = ScriptableObject.CreateInstance<InspectorSelectionTarget>();
            inspectorPreview.Bind(() => composition.CreateProperties(settings));
            Selection.activeObject = inspectorPreview;
            EditorUtility.SetDirty(inspectorPreview);
        }
        /// <summary>推动所有窗口共享的编辑器更新。</summary>
        private static void UpdateSharedEditor() => driver.Tick();
    }
}
