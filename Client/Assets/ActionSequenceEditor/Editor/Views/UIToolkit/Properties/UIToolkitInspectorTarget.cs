using System;
using UnityEngine;

namespace ActionSequenceEditor.Views.UIToolkit
{
    /// <summary>作为Unity Inspector的逐窗选择目标，不保存作者数据。</summary>
    public sealed class UIToolkitInspectorTarget : ScriptableObject
    {
        /// <summary>拥有当前资源或操作的对象。</summary>
        [NonSerialized] public ActionSequenceEditorWindow Owner;
    }
}
