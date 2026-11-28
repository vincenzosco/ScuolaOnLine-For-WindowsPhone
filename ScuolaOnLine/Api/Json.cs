using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ScuolaOnLine.Api
{
    /// <summary>
    /// Oggetto JSON. Windows Phone 8 non dispone di System.Text.Json, quindi il
    /// protocollo usa questo dizionario con un parser scritto a mano.
    /// </summary>
    internal sealed class JsonObject : Dictionary<string, object>
    {
        public JsonObject()
            : base(StringComparer.Ordinal)
        {
        }

        public string GetString(string key)
        {
            object value;
            return TryGetValue(key, out value) ? Json.AsString(value) : String.Empty;
        }

        public int GetInt(string key, int fallback)
        {
            object value;
            return TryGetValue(key, out value) ? (int)Json.AsLong(value, fallback) : fallback;
        }

        public long GetLong(string key, long fallback)
        {
            object value;
            return TryGetValue(key, out value) ? Json.AsLong(value, fallback) : fallback;
        }

        public bool GetBool(string key, bool fallback)
        {
            object value;
            return TryGetValue(key, out value) ? Json.AsBool(value) : fallback;
        }

        public JsonObject GetObject(string key)
        {
            object value;
            return TryGetValue(key, out value) ? Json.AsObject(value) : new JsonObject();
        }

        public List<object> GetArray(string key)
        {
            object value;
            return TryGetValue(key, out value) ? Json.AsArray(value) : new List<object>();
        }

        /// <summary>
        /// Elenco che accetta sia un array sia un oggetto indicizzato (per
        /// esempio gli allegati restituiti come { "0": {...}, "1": {...} }).
        /// </summary>
        public List<object> GetList(string key)
        {
            object value;
            return TryGetValue(key, out value) ? Json.AsList(value) : new List<object>();
        }
    }

    internal static class Json
    {
        public static JsonObject ParseObject(string text)
        {
            return AsObject(Parse(text));
        }

        public static object Parse(string text)
        {
            if (text == null)
                throw new FormatException("JSON vuoto.");

            Reader reader = new Reader(text);
            object value = reader.ReadValue();
            reader.SkipWhitespace();
            if (!reader.End)
                throw new FormatException("Caratteri inattesi dopo il JSON alla posizione " + reader.Position + ".");
            return value;
        }

        public static string Serialize(object value)
        {
            StringBuilder builder = new StringBuilder();
            Write(builder, value);
            return builder.ToString();
        }

        public static JsonObject AsObject(object value)
        {
            JsonObject obj = value as JsonObject;
            return obj ?? new JsonObject();
        }

        public static List<object> AsArray(object value)
        {
            List<object> list = value as List<object>;
            return list ?? new List<object>();
        }

        public static List<object> AsList(object value)
        {
            List<object> list = value as List<object>;
            if (list != null)
                return list;

            JsonObject obj = value as JsonObject;
            if (obj != null)
                return new List<object>(obj.Values);

            return new List<object>();
        }

        public static string AsString(object value)
        {
            if (value == null)
                return String.Empty;
            if (value is string)
                return (string)value;
            if (value is bool)
                return ((bool)value) ? "true" : "false";
            if (value is double)
                return ((double)value).ToString("R", CultureInfo.InvariantCulture);
            if (value is long)
                return ((long)value).ToString(CultureInfo.InvariantCulture);
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        public static long AsLong(object value, long fallback)
        {
            if (value == null)
                return fallback;
            if (value is long)
                return (long)value;
            if (value is int)
                return (int)value;
            if (value is double)
                return (long)(double)value;
            if (value is bool)
                return ((bool)value) ? 1 : 0;

            string text = value as string;
            if (text != null)
            {
                long parsed;
                if (Int64.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                    return parsed;
                double asDouble;
                if (Double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out asDouble))
                    return (long)asDouble;
            }
            return fallback;
        }

        public static double AsDouble(object value, double fallback)
        {
            if (value == null)
                return fallback;
            if (value is double)
                return (double)value;
            if (value is long)
                return (long)value;
            if (value is int)
                return (int)value;

            string text = value as string;
            double parsed;
            if (text != null && Double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                return parsed;
            return fallback;
        }

        public static bool AsBool(object value)
        {
            if (value is bool)
                return (bool)value;
            if (value is long)
                return (long)value != 0;
            if (value is int)
                return (int)value != 0;
            if (value is double)
                return (double)value != 0;
            string text = value as string;
            if (text == null)
                return false;
            text = text.Trim();
            return String.Equals(text, "true", StringComparison.OrdinalIgnoreCase)
                || String.Equals(text, "1", StringComparison.Ordinal);
        }

        private static void Write(StringBuilder builder, object value)
        {
            if (value == null)
            {
                builder.Append("null");
                return;
            }

            string text = value as string;
            if (text != null)
            {
                WriteString(builder, text);
                return;
            }

            if (value is bool)
            {
                builder.Append(((bool)value) ? "true" : "false");
                return;
            }

            if (value is long)
            {
                builder.Append(((long)value).ToString(CultureInfo.InvariantCulture));
                return;
            }

            if (value is int)
            {
                builder.Append(((int)value).ToString(CultureInfo.InvariantCulture));
                return;
            }

            if (value is double)
            {
                builder.Append(((double)value).ToString("R", CultureInfo.InvariantCulture));
                return;
            }

            JsonObject obj = value as JsonObject;
            if (obj != null)
            {
                builder.Append('{');
                bool first = true;
                foreach (KeyValuePair<string, object> pair in obj)
                {
                    if (!first)
                        builder.Append(',');
                    first = false;
                    WriteString(builder, pair.Key);
                    builder.Append(':');
                    Write(builder, pair.Value);
                }
                builder.Append('}');
                return;
            }

            List<object> list = value as List<object>;
            if (list != null)
            {
                builder.Append('[');
                for (int i = 0; i < list.Count; i++)
                {
                    if (i > 0)
                        builder.Append(',');
                    Write(builder, list[i]);
                }
                builder.Append(']');
                return;
            }

            throw new FormatException("Tipo non serializzabile: " + value.GetType().FullName);
        }

        private static void WriteString(StringBuilder builder, string value)
        {
            builder.Append('"');
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '\b':
                        builder.Append("\\b");
                        break;
                    case '\f':
                        builder.Append("\\f");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        if (c < ' ')
                            builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else
                            builder.Append(c);
                        break;
                }
            }
            builder.Append('"');
        }

        private sealed class Reader
        {
            private readonly string text;
            private int index;

            public Reader(string text)
            {
                this.text = text;
                this.index = 0;
            }

            public bool End
            {
                get { return index >= text.Length; }
            }

            public int Position
            {
                get { return index; }
            }

            public void SkipWhitespace()
            {
                while (index < text.Length)
                {
                    char c = text[index];
                    if (c == ' ' || c == '\t' || c == '\r' || c == '\n' || c == '\uFEFF')
                        index++;
                    else
                        break;
                }
            }

            public object ReadValue()
            {
                SkipWhitespace();
                if (End)
                    throw new FormatException("JSON troncato.");

                char c = text[index];
                switch (c)
                {
                    case '{':
                        return ReadObject();
                    case '[':
                        return ReadArray();
                    case '"':
                        return ReadString();
                    case 't':
                        Expect("true");
                        return true;
                    case 'f':
                        Expect("false");
                        return false;
                    case 'n':
                        Expect("null");
                        return null;
                    default:
                        return ReadNumber();
                }
            }

            private JsonObject ReadObject()
            {
                JsonObject obj = new JsonObject();
                index++; // {
                SkipWhitespace();
                if (!End && text[index] == '}')
                {
                    index++;
                    return obj;
                }

                while (true)
                {
                    SkipWhitespace();
                    if (End || text[index] != '"')
                        throw new FormatException("Attesa chiave JSON alla posizione " + index + ".");
                    string key = ReadString();
                    SkipWhitespace();
                    if (End || text[index] != ':')
                        throw new FormatException("Atteso ':' alla posizione " + index + ".");
                    index++;
                    obj[key] = ReadValue();
                    SkipWhitespace();
                    if (End)
                        throw new FormatException("Oggetto JSON non chiuso.");
                    if (text[index] == ',')
                    {
                        index++;
                        continue;
                    }
                    if (text[index] == '}')
                    {
                        index++;
                        return obj;
                    }
                    throw new FormatException("Atteso ',' o '}' alla posizione " + index + ".");
                }
            }

            private List<object> ReadArray()
            {
                List<object> list = new List<object>();
                index++; // [
                SkipWhitespace();
                if (!End && text[index] == ']')
                {
                    index++;
                    return list;
                }

                while (true)
                {
                    list.Add(ReadValue());
                    SkipWhitespace();
                    if (End)
                        throw new FormatException("Array JSON non chiuso.");
                    if (text[index] == ',')
                    {
                        index++;
                        continue;
                    }
                    if (text[index] == ']')
                    {
                        index++;
                        return list;
                    }
                    throw new FormatException("Atteso ',' o ']' alla posizione " + index + ".");
                }
            }

            private string ReadString()
            {
                index++; // "
                StringBuilder builder = new StringBuilder();
                while (true)
                {
                    if (End)
                        throw new FormatException("Stringa JSON non chiusa.");
                    char c = text[index++];
                    if (c == '"')
                        return builder.ToString();
                    if (c != '\\')
                    {
                        builder.Append(c);
                        continue;
                    }

                    if (End)
                        throw new FormatException("Escape JSON troncato.");
                    char escape = text[index++];
                    switch (escape)
                    {
                        case '"': builder.Append('"'); break;
                        case '\\': builder.Append('\\'); break;
                        case '/': builder.Append('/'); break;
                        case 'b': builder.Append('\b'); break;
                        case 'f': builder.Append('\f'); break;
                        case 'n': builder.Append('\n'); break;
                        case 'r': builder.Append('\r'); break;
                        case 't': builder.Append('\t'); break;
                        case 'u':
                            if (index + 4 > text.Length)
                                throw new FormatException("Escape unicode troncato.");
                            int code = Int32.Parse(text.Substring(index, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                            builder.Append((char)code);
                            index += 4;
                            break;
                        default:
                            throw new FormatException("Escape JSON non valido: \\" + escape);
                    }
                }
            }

            private object ReadNumber()
            {
                int start = index;
                if (!End && (text[index] == '-' || text[index] == '+'))
                    index++;
                bool isDouble = false;
                while (index < text.Length)
                {
                    char c = text[index];
                    if (c >= '0' && c <= '9')
                    {
                        index++;
                    }
                    else if (c == '.' || c == 'e' || c == 'E' || c == '-' || c == '+')
                    {
                        isDouble = true;
                        index++;
                    }
                    else
                    {
                        break;
                    }
                }

                if (start == index)
                    throw new FormatException("Numero JSON non valido alla posizione " + start);

                string token = text.Substring(start, index - start);
                if (!isDouble)
                {
                    long integer;
                    if (Int64.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out integer))
                        return integer;
                }

                double number;
                if (Double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
                    return number;
                throw new FormatException("Numero JSON non valido: " + token);
            }

            private void Expect(string token)
            {
                if (index + token.Length > text.Length || String.CompareOrdinal(text, index, token, 0, token.Length) != 0)
                    throw new FormatException("Atteso '" + token + "' alla posizione " + index + ".");
                index += token.Length;
            }
        }
    }
}
