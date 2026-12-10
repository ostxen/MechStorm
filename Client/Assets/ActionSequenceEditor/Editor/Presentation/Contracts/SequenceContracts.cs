using System;

namespace ActionSequenceEditor.Presentation
{
    /// <summary>弹窗只借用目录与输入校验，不自行构造存储设施。</summary>
    public interface ISequenceDialogCatalog
    {
        /// <summary>新建或保存时首选的目录。</summary>
        string DefaultSaveDirectory { get; }
        /// <summary>列出可用于创建文档的序列类型。</summary>
        Type[] CreationTypes();
        /// <summary>检查新建文档名称。</summary>
        string ValidateName(string value);
        /// <summary>确认目标可用于创建新文件。</summary>
        string ValidateNewPath(string path);
        /// <summary>仅检查文档扩展名，不解析文件内容。</summary>
        bool HasSupportedDocumentExtension(string path);
        /// <summary>列出已登记的序列文档路径。</summary>
        string[] DocumentPaths();
        /// <summary>可用于导出的格式标识。</summary>
        string[] ExportIds();
        /// <summary>导出格式在菜单中显示的名称。</summary>
        string[] ExportLabels();
        /// <summary>返回指定导出格式的扩展名。</summary>
        string ExportExtension(string id);
    }
    /// <summary>文档意图所需的宿主交互，不暴露文件系统或窗口控件。</summary>
    public interface ISequenceInteraction
    {
        /// <summary>让用户选择保存位置。</summary>
        string ChooseSavePath(bool saveAs);
        /// <summary>让用户选择要打开的文档。</summary>
        void PickDocument(Func<object, bool> selected);
        /// <summary>请求创建一个新的序列文档。</summary>
        void CreateDocument(Func<Type, string, bool> create);
        /// <summary>询问用户如何处理未保存的修改。</summary>
        SequenceSwitchChoice ConfirmSwitch(bool dirty);
        /// <summary>打开格式和路径选择窗口。</summary>
        void ShowExport(Func<string, string, bool> export);
        /// <summary>通知视图或宿主文档已保存。</summary>
        void Saved();
        /// <summary>撤回上一次可撤销的编辑。</summary>
        void Undo(bool redo);
    }
    /// <summary>切换文档时对未保存修改的处理选择。</summary>
    public enum SequenceSwitchChoice { Cancel, Save, Discard }
    /// <summary>来源身份是不透明宿主对象，读取和切换由文档适配器完成。</summary>
    public interface ISequenceNavigation
    {
        /// <summary>打开用户选中的序列资源。</summary>
        bool OpenPicked(object source, Func<bool> confirmSwitch);
        /// <summary>从指定路径打开并校验序列。</summary>
        void OpenPath(string path);
        /// <summary>关闭当前文档或窗口。</summary>
        void Close();
    }
    /// <summary>序列窗口可发起的文档命令。</summary>
    public enum SequenceIntent { Create, Open, Close, Save, SaveAs, Export, Undo, Redo }
}
