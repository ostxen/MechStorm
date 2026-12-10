using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ActionSequenceEditor.Serialization
{
    /// <summary>严格读写JSON；拒绝重复成员、尾随内容及非法数字。</summary>
    public static class JsonText
    {
        /// <summary>将 JSON 文本读为值树。</summary>
        public static JsonValue Parse(string text) => new Parser(text).Read();
        /// <summary>将 JSON 值树写为文本。</summary>
        public static string Print(JsonValue value, bool compact)
        {
            var output = new StringBuilder(); Write(value, output, compact, 0); return output.ToString();
        }
        /// <summary>为字符串生成合法的 JSON 引号与转义。</summary>
        private static void Quote(string value, StringBuilder output)
        {
            output.Append('"');
            foreach (var c in value)
            {
                switch (c)
                {
                    case '"': output.Append("\\\""); break;
                    case '\\': output.Append("\\\\"); break;
                    case '\n': output.Append("\\n"); break;
                    case '\r': output.Append("\\r"); break;
                    case '\t': output.Append("\\t"); break;
                    default: if (c < 32 || char.IsSurrogate(c)) output.Append("\\u").Append(((int)c).ToString("x4")); else output.Append(c); break;
                }
            }
            output.Append('"');
        }
        /// <summary>在指定端点间绘制线段。</summary>
        private static void Line(StringBuilder output, bool compact, int depth)
        { if (!compact) output.Append('\n').Append(' ', depth * 2); }
        /// <summary>按指定缩进或紧凑格式写出值树。</summary>
        private static void Write(JsonValue value, StringBuilder output, bool compact, int depth)
        {
            switch (value.Kind)
            {
                case JsonValue.ValueKind.Null: output.Append("null"); break;
                case JsonValue.ValueKind.Boolean:
                case JsonValue.ValueKind.Number: output.Append(value.Scalar); break;
                case JsonValue.ValueKind.String: Quote(value.Scalar, output); break;
                case JsonValue.ValueKind.Array:
                    output.Append('[');
                    for (var i = 0; i < value.Items.Count; i++) { if (i != 0) output.Append(','); Line(output, compact, depth + 1); Write(value.Items[i], output, compact, depth + 1); }
                    if (value.Items.Count != 0) Line(output, compact, depth); output.Append(']'); break;
                case JsonValue.ValueKind.Object:
                    output.Append('{'); var first = true;
                    foreach (var pair in value.Members) { if (!first) output.Append(','); first = false; Line(output, compact, depth + 1); Quote(pair.Key, output); output.Append(compact ? ":" : ": "); Write(pair.Value, output, compact, depth + 1); }
                    if (!first) Line(output, compact, depth); output.Append('}'); break;
            }
        }
        /// <summary>逐字符解析并限制嵌套深度，不加载或构造业务类型。</summary>
        private sealed class Parser
        {
            /// <summary>显示内容或本地化文字来源。</summary>
            private readonly string text;
            /// <summary>解析器当前读取的字符位置。</summary>
            private int position;
            /// <summary>用显示内容或本地化文字来源初始化 Parser。</summary>
            public Parser(string text) { this.text = text ?? throw new InvalidDataException("$: missing JSON."); }
            /// <summary>本次操作的错误说明。</summary>
            private InvalidDataException Error() => new InvalidDataException("$: invalid JSON at offset " + position + ".");
            /// <summary>相邻控件的间距（像素）。</summary>
            private void Space() { while (position < text.Length && (text[position] == ' ' || text[position] == '\t' || text[position] == '\r' || text[position] == '\n')) position++; }
            /// <summary>尝试消费指定字符。</summary>
            private bool Take(char c) { Space(); if (position >= text.Length || text[position] != c) return false; position++; return true; }
            /// <summary>读取当前内容。</summary>
            public JsonValue Read() { var value = Value(0); Space(); if (position != text.Length) throw Error(); return value; }
            /// <summary>当前字段值。</summary>
            private JsonValue Value(int depth)
            {
                if (depth > 128) throw Error(); Space(); if (position >= text.Length) throw Error();
                var c = text[position];
                if (c == '"') return JsonValue.String(Text());
                if (Take('{'))
                {
                    var members = new Dictionary<string, JsonValue>(StringComparer.Ordinal);
                    if (!Take('}')) do { Space(); if (position >= text.Length || text[position] != '"') throw Error(); var key = Text(); if (!Take(':') || members.ContainsKey(key)) throw Error(); members.Add(key, Value(depth + 1)); if (Take('}')) return JsonValue.Object(members); } while (Take(','));
                    else return JsonValue.Object(members);
                    throw Error();
                }
                if (Take('['))
                {
                    var items = new List<JsonValue>();
                    if (!Take(']')) do { items.Add(Value(depth + 1)); if (Take(']')) return JsonValue.List(items); } while (Take(','));
                    else return JsonValue.List(items);
                    throw Error();
                }
                foreach (var literal in new[] { "null", "true", "false" })
                    if (position + literal.Length <= text.Length && string.CompareOrdinal(text, position, literal, 0, literal.Length) == 0)
                    { position += literal.Length; return literal == "null" ? JsonValue.Null() : JsonValue.Boolean(literal == "true"); }
                var start = position;
                if (c == '-') position++;
                if (position >= text.Length) throw Error();
                if (text[position] == '0') position++;
                else { if (text[position] < '1' || text[position] > '9') throw Error(); Digits(); }
                if (position < text.Length && text[position] == '.') { position++; RequireDigits(); }
                if (position < text.Length && (text[position] == 'e' || text[position] == 'E')) { position++; if (position < text.Length && (text[position] == '+' || text[position] == '-')) position++; RequireDigits(); }
                return JsonValue.Number(text.Substring(start, position - start));
            }
            /// <summary>读取连续数字字符。</summary>
            private void Digits() { while (position < text.Length && text[position] >= '0' && text[position] <= '9') position++; }
            /// <summary>要求当前位置具有合法数字。</summary>
            private void RequireDigits() { var start = position; Digits(); if (position == start) throw Error(); }
            /// <summary>供界面显示的文字。</summary>
            private string Text()
            {
                if (!Take('"')) throw Error(); var output = new StringBuilder();
                while (position < text.Length)
                {
                    var c = text[position++]; if (c == '"') return output.ToString(); if (c < 32) throw Error();
                    if (c != '\\') { output.Append(c); continue; }
                    if (position >= text.Length) throw Error();
                    switch (text[position++])
                    {
                        case '"': output.Append('"'); break; case '\\': output.Append('\\'); break; case '/': output.Append('/'); break;
                        case 'b': output.Append('\b'); break; case 'f': output.Append('\f'); break; case 'n': output.Append('\n'); break; case 'r': output.Append('\r'); break; case 't': output.Append('\t'); break;
                        case 'u':
                            if (position + 4 > text.Length || !ushort.TryParse(text.Substring(position, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code)) throw Error();
                            output.Append((char)code); position += 4; break;
                        default: throw Error();
                    }
                }
                throw Error();
            }
        }
    }
}
