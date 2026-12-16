using System;
using System.Globalization;
using System.Text;

namespace G3MM4.Gameplay.Inference.Runtime
{
    /// <summary>
    /// Hand-rolled JSON helpers for Ollama's HTTP protocol. Kept as a
    /// separate utility so it can be unit-tested via reflection without
    /// pulling in the whole MonoBehaviour engine, and so we don't depend on
    /// Newtonsoft or System.Text.Json in the runtime.
    /// </summary>
    public static class OllamaJson
    {
        /// <summary>
        /// Escape a string for inclusion inside a JSON string literal
        /// (control chars, quotes, backslashes → escape sequences).
        /// </summary>
        public static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            var sb = new StringBuilder(s.Length + 8);
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"':  sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b");  break;
                    case '\f': sb.Append("\\f");  break;
                    case '\n': sb.Append("\\n");  break;
                    case '\r': sb.Append("\\r");  break;
                    case '\t': sb.Append("\\t");  break;
                    default:
                        if (c < 0x20) sb.Append($"\\u{(int)c:x4}");
                        else sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }

        /// <summary>
        /// Minimal extractor for a string field in a flat JSON object.
        /// Good enough for Ollama's line-delimited response chunks, where the
        /// field of interest is always a plain string. Returns empty string
        /// when the field is missing or not a string.
        /// </summary>
        public static string ExtractField(string json, string field)
        {
            if (string.IsNullOrEmpty(json)) return string.Empty;

            string needle = $"\"{field}\"";
            int start = json.IndexOf(needle, StringComparison.Ordinal);
            if (start < 0) return string.Empty;
            start += needle.Length;

            while (start < json.Length && char.IsWhiteSpace(json[start])) start++;
            if (start >= json.Length || json[start] != ':') return string.Empty;

            start++;
            while (start < json.Length && char.IsWhiteSpace(json[start])) start++;
            if (start >= json.Length || json[start] != '"') return string.Empty;

            start++;
            return DecodeString(json, start);
        }

        private static string DecodeString(string json, int start)
        {
            var sb = new StringBuilder();
            for (int i = start; i < json.Length; i++)
            {
                char c = json[i];
                if (c == '\\' && i + 1 < json.Length)
                {
                    i = AppendEscape(json, i, sb);
                }
                else if (c == '"')
                {
                    break;
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static int AppendEscape(string json, int backslashIndex, StringBuilder sb)
        {
            char n = json[backslashIndex + 1];
            switch (n)
            {
                case '"':  sb.Append('"');  break;
                case '\\': sb.Append('\\'); break;
                case '/':  sb.Append('/');  break;
                case 'b':  sb.Append('\b'); break;
                case 'f':  sb.Append('\f'); break;
                case 'n':  sb.Append('\n'); break;
                case 'r':  sb.Append('\r'); break;
                case 't':  sb.Append('\t'); break;
                case 'u':
                    if (backslashIndex + 5 < json.Length &&
                        int.TryParse(json.Substring(backslashIndex + 2, 4),
                            NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code))
                    {
                        sb.Append((char)code);
                        return backslashIndex + 5; // consumed \uXXXX
                    }
                    break;
            }
            return backslashIndex + 1; // consumed \?
        }
    }
}
