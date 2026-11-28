using System;
using System.Collections.Generic;
using System.Text;

namespace ScuolaOnLine
{
    /// <summary>
    /// Le descrizioni dell'API arrivano come frammenti HTML: qui diventano testo
    /// semplice, preservando a capo e ripulendo i tag.
    /// </summary>
    internal static class HtmlText
    {
        private static readonly Dictionary<string, string> Entities = CreateEntities();

        private static Dictionary<string, string> CreateEntities()
        {
            // Confronto sensibile alle maiuscole: &agrave; e &Agrave; sono entità diverse.
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.Ordinal);
            map["nbsp"] = " ";
            map["amp"] = "&";
            map["lt"] = "<";
            map["gt"] = ">";
            map["quot"] = "\"";
            map["apos"] = "'";
            map["agrave"] = "\u00E0";
            map["egrave"] = "\u00E8";
            map["eacute"] = "\u00E9";
            map["igrave"] = "\u00EC";
            map["ograve"] = "\u00F2";
            map["ugrave"] = "\u00F9";
            map["Agrave"] = "\u00C0";
            map["Egrave"] = "\u00C8";
            map["Igrave"] = "\u00CC";
            map["Ograve"] = "\u00D2";
            map["Ugrave"] = "\u00D9";
            map["rsquo"] = "\u2019";
            map["lsquo"] = "\u2018";
            map["ldquo"] = "\u201C";
            map["rdquo"] = "\u201D";
            map["hellip"] = "\u2026";
            map["ndash"] = "\u2013";
            map["mdash"] = "\u2014";
            map["deg"] = "\u00B0";
            map["euro"] = "\u20AC";
            return map;
        }

        public static string ToPlainText(string html)
        {
            if (String.IsNullOrEmpty(html))
                return String.Empty;

            StringBuilder output = new StringBuilder(html.Length);
            int i = 0;
            while (i < html.Length)
            {
                char c = html[i];
                if (c == '<')
                {
                    int close = html.IndexOf('>', i + 1);
                    if (close < 0)
                        break;

                    string tag = html.Substring(i + 1, close - i - 1).Trim().ToLowerInvariant();
                    if (tag.StartsWith("br", StringComparison.Ordinal) ||
                        tag.StartsWith("/p", StringComparison.Ordinal) ||
                        tag.StartsWith("/div", StringComparison.Ordinal) ||
                        tag.StartsWith("/li", StringComparison.Ordinal) ||
                        tag.StartsWith("/tr", StringComparison.Ordinal) ||
                        tag.StartsWith("p", StringComparison.Ordinal))
                    {
                        if (output.Length > 0 && output[output.Length - 1] != '\n')
                            output.Append('\n');
                    }
                    i = close + 1;
                    continue;
                }

                if (c == '&')
                {
                    int semicolon = html.IndexOf(';', i + 1);
                    if (semicolon > i && semicolon - i <= 10)
                    {
                        string entity = html.Substring(i + 1, semicolon - i - 1);
                        string decoded = DecodeEntity(entity);
                        if (decoded != null)
                        {
                            output.Append(decoded);
                            i = semicolon + 1;
                            continue;
                        }
                    }
                }

                output.Append(c);
                i++;
            }

            string text = output.ToString().Replace("\r\n", "\n").Replace('\r', '\n');
            while (text.Contains("\n\n\n"))
                text = text.Replace("\n\n\n", "\n\n");
            return text.Trim();
        }

        public static string ToSingleLine(string html)
        {
            string text = ToPlainText(html).Replace('\n', ' ');
            while (text.Contains("  "))
                text = text.Replace("  ", " ");
            return text.Trim();
        }

        private static string DecodeEntity(string entity)
        {
            if (entity.StartsWith("#x", StringComparison.OrdinalIgnoreCase))
            {
                int code;
                if (Int32.TryParse(entity.Substring(2), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out code))
                    return ((char)code).ToString();
                return null;
            }

            if (entity.StartsWith("#", StringComparison.OrdinalIgnoreCase))
            {
                int code;
                if (Int32.TryParse(entity.Substring(1), out code))
                    return ((char)code).ToString();
                return null;
            }

            string value;
            return Entities.TryGetValue(entity, out value) ? value : null;
        }
    }
}
