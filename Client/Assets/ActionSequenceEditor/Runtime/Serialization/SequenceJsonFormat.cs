using ActionSequenceEditor.Model;
using System;
using System.IO;
using System.Linq;
using System.Text;

namespace ActionSequenceEditor.Serialization
{
    /// <summary>只接受完整 v2 封套，预检通过后才建立候选作者图。</summary>
    public sealed class SequenceJsonFormat : ISequenceFormat
    {
        /// <summary>当前条目的标识。</summary>
        public string Id => "actioneditor.json";
        /// <summary>格式在选择器中显示的名称。</summary>
        public string DisplayName => "JSON (.json)";
        /// <summary>用于文件筛选的扩展名。</summary>
        public string Extension => ".json";
        /// <summary>是否支持读入此格式。</summary>
        public bool CanRead => true;
        /// <summary>是否支持写出此格式。</summary>
        public bool CanWrite => true;
        /// <summary>是否允许作为导出格式。</summary>
        public bool CanExport => true;
        /// <summary>读写 JSON 文档使用的 UTF-8 编码。</summary>
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        /// <summary>按指定格式写出文档内容。</summary>
        public byte[] Serialize(ActionSequence sequence, SequenceFormatOptions options, SequenceFormatContext context)
        {
            if (sequence == null) throw new InvalidDataException("$.document: missing document.");
            var tree = JsonValueConverter.Capture(sequence, typeof(ActionSequence), context);
            SequenceGraphValidation.RequireValid(sequence);
            var envelope = JsonValueConverter.Map(("format", JsonValue.String(Id)),
                ("version", JsonValue.Number("2")), ("document", tree));
            return Utf8.GetBytes(JsonText.Print(envelope, options.Compact));
        }
        /// <summary>从指定格式的内容还原序列。</summary>
        public ActionSequence Deserialize(byte[] bytes, SequenceFormatContext context)
        {
            if (bytes == null || bytes.Length == 0) throw new InvalidDataException("$: empty document.");
            JsonValue envelope;
            try { envelope = JsonText.Parse(Utf8.GetString(bytes)); }
            catch (DecoderFallbackException error) { throw new InvalidDataException("$: invalid UTF-8 document.", error); }
            if (envelope.Kind != JsonValue.ValueKind.Object
                || !envelope.Members.Keys.OrderBy(k => k, StringComparer.Ordinal).SequenceEqual(new[] { "document", "format", "version" })
                || envelope.Members["format"].Kind != JsonValue.ValueKind.String || envelope.Members["format"].Scalar != Id
                || envelope.Members["version"].Kind != JsonValue.ValueKind.Number || envelope.Members["version"].Scalar != "2")
                throw new InvalidDataException("$: unsupported format, version or envelope members.");
            var candidate = JsonValueConverter.Restore(envelope.Members["document"], typeof(ActionSequence), context) as ActionSequence;
            SequenceGraphValidation.Initialize(candidate, context);
            return candidate;
        }
    }
}
