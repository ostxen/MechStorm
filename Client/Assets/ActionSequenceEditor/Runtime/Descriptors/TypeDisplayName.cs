using System;
using System.Text.RegularExpressions;

namespace ActionSequenceEditor
{
    /// <summary>为未指定显示名称的类型生成默认名称。</summary>
    public static class TypeDisplayName
    {
        /// <summary>将类型名的首字母大写，并分开小写字母与后续大写字母。</summary>
        public static string From(Type type)
        {
            var name = type.Name;
            name = char.ToUpper(name[0]) + name.Substring(1);
            return Regex.Replace(name, "(?<=[a-z])([A-Z])", " $1").Trim();
        }
    }
}