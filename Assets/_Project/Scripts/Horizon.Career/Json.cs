using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Horizon.Career
{
    /// <summary>
    /// Just enough JSON for one save file. This assembly has no engine and so no JsonUtility, and what it
    /// reads may have been cut off halfway: anything that is not JSON is a null and never an exception.
    /// </summary>
    public static class Json
    {
        public static string Write(object value)
        {
            var text = new StringBuilder(4096);
            Append(text, value);
            return text.ToString();
        }

        private static void Append(StringBuilder text, object value)
        {
            switch (value)
            {
                case null:
                    text.Append("null");
                    break;
                case string s:
                    AppendString(text, s);
                    break;
                case bool b:
                    text.Append(b ? "true" : "false");
                    break;
                case IDictionary<string, object> map:
                {
                    text.Append('{');
                    bool first = true;
                    foreach (KeyValuePair<string, object> pair in map)
                    {
                        if (!first)
                        {
                            text.Append(',');
                        }

                        first = false;
                        AppendString(text, pair.Key);
                        text.Append(':');
                        Append(text, pair.Value);
                    }

                    text.Append('}');
                    break;
                }

                case System.Collections.IEnumerable list:
                {
                    text.Append('[');
                    bool first = true;
                    foreach (object item in list)
                    {
                        if (!first)
                        {
                            text.Append(',');
                        }

                        first = false;
                        Append(text, item);
                    }

                    text.Append(']');
                    break;
                }

                case float f:
                    text.Append(f.ToString("R", CultureInfo.InvariantCulture));
                    break;
                case double d:
                    text.Append(d.ToString("R", CultureInfo.InvariantCulture));
                    break;
                default:
                    text.Append(System.Convert.ToString(value, CultureInfo.InvariantCulture));
                    break;
            }
        }

        private static void AppendString(StringBuilder text, string s)
        {
            text.Append('"');
            foreach (char c in s)
            {
                if (c == '"' || c == '\\')
                {
                    text.Append('\\').Append(c);
                }
                else if (c < ' ')
                {
                    text.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                }
                else
                {
                    text.Append(c);
                }
            }

            text.Append('"');
        }

        /// <summary>The object the text holds, or null if it is not a whole one.</summary>
        public static Dictionary<string, object> ReadObject(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            int at = 0;
            if (!TryRead(text, ref at, 0, out object value))
            {
                return null;
            }

            Skip(text, ref at);
            return at == text.Length ? value as Dictionary<string, object> : null;
        }

        private static void Skip(string text, ref int at)
        {
            while (at < text.Length && char.IsWhiteSpace(text[at]))
            {
                at++;
            }
        }

        private static bool TryRead(string text, ref int at, int depth, out object value)
        {
            value = null;
            Skip(text, ref at);
            if (at >= text.Length || depth > 32)
            {
                return false;
            }

            switch (text[at])
            {
                case '{':
                    return TryReadObject(text, ref at, depth, out value);
                case '[':
                    return TryReadList(text, ref at, depth, out value);
                case '"':
                {
                    bool read = TryReadString(text, ref at, out string s);
                    value = s;
                    return read;
                }

                case 't':
                    value = true;
                    return TryWord(text, ref at, "true");
                case 'f':
                    value = false;
                    return TryWord(text, ref at, "false");
                case 'n':
                    return TryWord(text, ref at, "null");
                default:
                {
                    int from = at;
                    while (at < text.Length && "+-.eE0123456789".IndexOf(text[at]) >= 0)
                    {
                        at++;
                    }

                    bool read = double.TryParse(
                        text.Substring(from, at - from), NumberStyles.Float, CultureInfo.InvariantCulture,
                        out double number);
                    value = number;
                    return read;
                }
            }
        }

        private static bool TryWord(string text, ref int at, string word)
        {
            if (string.CompareOrdinal(text, at, word, 0, word.Length) != 0)
            {
                return false;
            }

            at += word.Length;
            return true;
        }

        private static bool TryReadObject(string text, ref int at, int depth, out object value)
        {
            var map = new Dictionary<string, object>();
            value = map;
            at++;
            Skip(text, ref at);
            if (at < text.Length && text[at] == '}')
            {
                at++;
                return true;
            }

            while (at < text.Length)
            {
                Skip(text, ref at);
                if (at >= text.Length || text[at] != '"' || !TryReadString(text, ref at, out string key))
                {
                    return false;
                }

                Skip(text, ref at);
                if (at >= text.Length || text[at] != ':')
                {
                    return false;
                }

                at++;
                if (!TryRead(text, ref at, depth + 1, out object item))
                {
                    return false;
                }

                map[key] = item;
                Skip(text, ref at);
                if (at >= text.Length)
                {
                    return false;
                }

                char next = text[at++];
                if (next == '}')
                {
                    return true;
                }

                if (next != ',')
                {
                    return false;
                }
            }

            return false;
        }

        private static bool TryReadList(string text, ref int at, int depth, out object value)
        {
            var list = new List<object>();
            value = list;
            at++;
            Skip(text, ref at);
            if (at < text.Length && text[at] == ']')
            {
                at++;
                return true;
            }

            while (at < text.Length)
            {
                if (!TryRead(text, ref at, depth + 1, out object item))
                {
                    return false;
                }

                list.Add(item);
                Skip(text, ref at);
                if (at >= text.Length)
                {
                    return false;
                }

                char next = text[at++];
                if (next == ']')
                {
                    return true;
                }

                if (next != ',')
                {
                    return false;
                }
            }

            return false;
        }

        private static bool TryReadString(string text, ref int at, out string value)
        {
            var built = new StringBuilder();
            value = null;
            at++;
            while (at < text.Length)
            {
                char c = text[at++];
                if (c == '"')
                {
                    value = built.ToString();
                    return true;
                }

                if (c != '\\')
                {
                    built.Append(c);
                    continue;
                }

                if (at >= text.Length)
                {
                    return false;
                }

                char escaped = text[at++];
                switch (escaped)
                {
                    case 'n': built.Append('\n'); break;
                    case 't': built.Append('\t'); break;
                    case 'r': built.Append('\r'); break;
                    case 'u':
                        if (at + 4 > text.Length || !int.TryParse(
                                text.Substring(at, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture,
                                out int code))
                        {
                            return false;
                        }

                        built.Append((char)code);
                        at += 4;
                        break;
                    default: built.Append(escaped); break;
                }
            }

            return false;
        }

        public static int Int(Dictionary<string, object> map, string key, int otherwise = 0) =>
            map != null && map.TryGetValue(key, out object v) && v is double d
            && d >= int.MinValue && d <= int.MaxValue ? (int)d : otherwise;

        public static float Float(Dictionary<string, object> map, string key, float otherwise = 0f) =>
            map != null && map.TryGetValue(key, out object v) && v is double d && !double.IsNaN(d)
            && !double.IsInfinity(d) ? (float)d : otherwise;

        public static string Text(Dictionary<string, object> map, string key, string otherwise = "") =>
            map != null && map.TryGetValue(key, out object v) && v is string s ? s : otherwise;

        public static List<object> List(Dictionary<string, object> map, string key) =>
            map != null && map.TryGetValue(key, out object v) && v is List<object> l ? l : new List<object>();

        public static Dictionary<string, object> Map(Dictionary<string, object> map, string key) =>
            map != null && map.TryGetValue(key, out object v) && v is Dictionary<string, object> m
                ? m
                : new Dictionary<string, object>();
    }
}
