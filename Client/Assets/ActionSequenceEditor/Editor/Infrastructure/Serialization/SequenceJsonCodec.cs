using ActionSequenceEditor.Model;
using System;
using System.IO;
using System.Linq;
using System.Text;
using ActionSequenceEditor.Serialization;

namespace ActionSequenceEditor.Infrastructure
{
    /// <summary>协调严格JSON格式与隔离快照，不自行提交文件。</summary>
    public static class SequenceJsonCodec
    {
        /// <summary>当前使用的序列文档格式。</summary>
        private static ISequenceFormat Format => SequenceFormats.Registry.ById("actioneditor.json");
        /// <summary>将内容编码为可保存的表示。</summary>
        public static string Encode(ActionSequence sequence) => Encoding.UTF8.GetString(Format.Serialize(
            SequenceCopy.Capture(sequence, false), new SequenceFormatOptions(false), SequenceFormats.Context));
        /// <summary>从持久化表示还原内容。</summary>
        public static ActionSequence Decode(string json) => Format.Deserialize(new UTF8Encoding(false, true).GetBytes(json ?? ""), SequenceFormats.Context);
        /// <summary>拒绝不符合序列约束的内容。</summary>
        public static void RequireValid(ActionSequence sequence)
        {
            SequenceGraphValidation.RequireValid(sequence);
            JsonValueConverter.Capture(sequence, typeof(ActionSequence), SequenceFormats.Context);
        }
        /// <summary>生成不改变当前文档的保存快照。</summary>
        public static string CreateSaveSnapshot(ActionSequence sequence) => Encoding.UTF8.GetString(Format.Serialize(
            SequenceCopy.Capture(sequence, true), new SequenceFormatOptions(false), SequenceFormats.Context));
        /// <summary>生成用于比较内容是否变化的标识。</summary>
        public static string GetContentKey(ActionSequence sequence) => SequenceCopy.GetContentKey(sequence);
        /// <summary>从快照计算内容比较标识。</summary>
        public static string GetSnapshotContentKey(string snapshot) => GetContentKey(Decode(snapshot));
        /// <summary>检查写出后读回的内容差异。</summary>
        public static string[] InspectReadbackDifferences(ActionSequence sequence)
        {
            if (sequence == null) return Array.Empty<string>();
            var snapshot = CreateSaveSnapshot(sequence);
            return ReadbackDifferences(snapshot, Decode(snapshot));
        }
        /// <summary>对比原始快照与读回图，不能把两边同时初始化而掩盖内容变化。</summary>
        public static string[] ReadbackDifferences(string source, ActionSequence decoded)
        {
            var before = (ActionSequence)JsonValueConverter.Restore(JsonText.Parse(source).Members["document"], typeof(ActionSequence), SequenceFormats.Context);
            var changes = new System.Collections.Generic.List<string>();
            FindDifferences(JsonValueConverter.Capture(before, typeof(ActionSequence), SequenceFormats.Context),
                JsonValueConverter.Capture(decoded, typeof(ActionSequence), SequenceFormats.Context), "$", changes);
            return changes.ToArray();
        }
        /// <summary>定位两份内容不一致的位置。</summary>
        private static void FindDifferences(JsonValue before, JsonValue after, string path, System.Collections.Generic.List<string> changes)
        {
            if (before.Members != null && after.Members != null)
            {
                foreach (var key in before.Members.Keys.Union(after.Members.Keys))
                {
                    if (!before.Members.TryGetValue(key, out var a) || !after.Members.TryGetValue(key, out var b)) changes.Add(path + "." + key + " (missing)");
                    else FindDifferences(a, b, path + "." + key, changes);
                }
            }
            else if (before.Items != null && after.Items != null)
            {
                if (before.Items.Count != after.Items.Count) changes.Add(path + " (count)");
                for (var i = 0; i < Math.Min(before.Items.Count, after.Items.Count); i++) FindDifferences(before.Items[i], after.Items[i], path + "[" + i + "]", changes);
            }
            else if (before.Kind != after.Kind || before.Scalar != after.Scalar) changes.Add(path + " (value)");
        }
    }
}
