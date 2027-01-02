using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BattleSim.Core
{
    /// <summary>
    /// A small JSON reader with no dependencies, so the core runs the same in Unity and in plain .NET tests.
    /// Objects become Dictionary&lt;string, object&gt;, arrays List&lt;object&gt;, numbers double.
    /// </summary>
    public static class MiniJson
    {
        public static object Parse(string text)
        {
            var p = new Parser(text);
            p.SkipSpace();
            var value = p.Value();
            p.SkipSpace();
            if (!p.AtEnd) throw p.Error("extra text after JSON");
            return value;
        }

        sealed class Parser
        {
            readonly string s;
            int i;
            public Parser(string text) { s = text ?? throw new ArgumentNullException(nameof(text)); }
            public bool AtEnd => i >= s.Length;

            public FormatException Error(string what) => new FormatException($"JSON: {what} at {i}");

            public void SkipSpace()
            {
                while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
            }

            char Next()
            {
                if (i >= s.Length) throw Error("unexpected end");
                return s[i++];
            }

            void Expect(string word)
            {
                if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0) throw Error($"expected {word}");
                i += word.Length;
            }

            public object Value()
            {
                if (AtEnd) throw Error("unexpected end");
                switch (s[i])
                {
                    case '{': return Obj();
                    case '[': return Arr();
                    case '"': return Str();
                    case 't': Expect("true"); return true;
                    case 'f': Expect("false"); return false;
                    case 'n': Expect("null"); return null;
                    default: return Num();
                }
            }

            Dictionary<string, object> Obj()
            {
                var d = new Dictionary<string, object>();
                i++;
                SkipSpace();
                if (!AtEnd && s[i] == '}') { i++; return d; }
                while (true)
                {
                    SkipSpace();
                    if (AtEnd || s[i] != '"') throw Error("expected key");
                    var key = Str();
                    SkipSpace();
                    if (Next() != ':') throw Error("expected ':'");
                    SkipSpace();
                    d[key] = Value();
                    SkipSpace();
                    var c = Next();
                    if (c == '}') return d;
                    if (c != ',') throw Error("expected ',' or '}'");
                }
            }

            List<object> Arr()
            {
                var a = new List<object>();
                i++;
                SkipSpace();
                if (!AtEnd && s[i] == ']') { i++; return a; }
                while (true)
                {
                    SkipSpace();
                    a.Add(Value());
                    SkipSpace();
                    var c = Next();
                    if (c == ']') return a;
                    if (c != ',') throw Error("expected ',' or ']'");
                }
            }

            string Str()
            {
                i++; // opening quote
                var sb = new StringBuilder();
                while (true)
                {
                    var c = Next();
                    if (c == '"') return sb.ToString();
                    if (c != '\\') { sb.Append(c); continue; }
                    var e = Next();
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (i + 4 > s.Length) throw Error("bad \\u escape");
                            sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                            i += 4;
                            break;
                        default: throw Error("bad escape");
                    }
                }
            }

            double Num()
            {
                int start = i;
                while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
                if (start == i) throw Error("unexpected character");
                return double.Parse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
            }
        }
    }
}
