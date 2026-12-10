using System;
using System.Collections.Generic;

namespace ActionSequenceEditor.Presentation
{
    /// <summary>宿主提供当前可创建类型，不把反射发现或Editor菜单交给视图。</summary>
    public interface ITimelineTypeCatalog
    {
        /// <summary>列出给定基类的可选派生类型。</summary>
        IReadOnlyList<TimelineTypeChoice> DerivedFrom(Type baseType);
    }
    /// <summary>时间轴创建菜单中的类型选项。</summary>
    public readonly struct TimelineTypeChoice
    {
        /// <summary>值对应的实际类型。</summary>
        public readonly Type Type;
        /// <summary>菜单项的名称和分类。</summary>
        public readonly string Name, Category;
        /// <summary>用菜单项或资源对应的类型和显示给用户的名称初始化 TimelineTypeChoice。</summary>
        public TimelineTypeChoice(Type type, string name, string category) { Type = type; Name = name; Category = category; }
    }
    /// <summary>菜单描述保存已校验的意图，执行时应用用例仍会重新校验。</summary>
    public sealed class TimelineMenuEntry
    {
        /// <summary>供界面显示的文字。</summary>
        public string Text { get; }
        /// <summary>当前项是否允许执行。</summary>
        public bool Enabled { get; }
        /// <summary>菜单项是否显示勾选。</summary>
        public bool Checked { get; }
        /// <summary>执行用户选择的操作。</summary>
        public Action Invoke { get; }
        /// <summary>用显示内容或本地化文字来源和当前项是否允许执行初始化 TimelineMenuEntry。</summary>
        public TimelineMenuEntry(string text, bool enabled, Action invoke, bool check = false)
        { Text = text; Enabled = enabled; Invoke = invoke; Checked = check; }
    }
    /// <summary>原生确认框和重命名窗口由宿主处理，不进入领域或表现计算。</summary>
    public interface ITimelineDialogs
    {
        /// <summary>删除指定目标。</summary>
        void Delete(string title, Action confirmed);
        /// <summary>修改显示名称。</summary>
        void Rename(string initialName, Action<string> submit);
    }
}
