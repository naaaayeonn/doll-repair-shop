using System;
using System.Collections.Generic;
using System.Globalization;

namespace DollShop.Core.Spec
{
    // A deliberately small expression language. It never executes C# or reflection.
    public sealed class ConditionContext
    {
        private readonly Dictionary<string, object> values = new Dictionary<string, object>(StringComparer.Ordinal);
        public ConditionContext Set(string name, object value) { values[name] = value; return this; }
        public bool TryGet(string name, out object value) => values.TryGetValue(name, out value);
    }

    public sealed class SpecCondition
    {
        private readonly Func<ConditionContext, bool> evaluate;
        public string[] Identifiers { get; }
        internal SpecCondition(Func<ConditionContext, bool> evaluate, string[] identifiers) { this.evaluate = evaluate; Identifiers = identifiers; }
        public bool Evaluate(ConditionContext context) => context != null && evaluate(context);
    }

    public static class ConditionParser
    {
        public static bool TryParse(string expression, out SpecCondition condition, out string error)
        {
            condition = null;
            try
            {
                var parser = new Parser(expression ?? "");
                var node = parser.Or();
                parser.RequireEnd();
                condition = new SpecCondition(node, parser.Identifiers.ToArray());
                error = null;
                return true;
            }
            catch (FormatException e) { error = e.Message; return false; }
        }

        private sealed class Token
        {
            public string text;
            public int offset;
            public bool quoted;
        }

        private sealed class Parser
        {
            private readonly List<Token> tokens = new List<Token>();
            private int index, depth;
            public readonly List<string> Identifiers = new List<string>();
            private Token Current => tokens[index];
            public Parser(string source)
            {
                if (source.Length > 8192) throw new FormatException("조건식이 너무 깁니다 (최대 8192자).");
                for (int i = 0; i < source.Length;)
                {
                    if (char.IsWhiteSpace(source[i])) { i++; continue; }
                    int start = i;
                    char c = source[i++];
                    if (c == '\'' || c == '"')
                    {
                        var value = new System.Text.StringBuilder();
                        bool closed = false;
                        while (i < source.Length)
                        {
                            char next = source[i++];
                            if (next == c) { closed = true; break; }
                            if (next == '\\' && i < source.Length) next = source[i++];
                            value.Append(next);
                        }
                        if (!closed) throw new FormatException($"조건식 {start + 1}번째 문자: 따옴표가 닫히지 않았습니다.");
                        tokens.Add(new Token { text = value.ToString(), offset = start, quoted = true });
                    }
                    else if ("()=<>!".IndexOf(c) >= 0)
                    {
                        if (i < source.Length && source[i] == '=' && c != '(' && c != ')') i++;
                        tokens.Add(new Token { text = source.Substring(start, i - start), offset = start });
                    }
                    else
                    {
                        while (i < source.Length && !char.IsWhiteSpace(source[i]) && "()=<>!\"'".IndexOf(source[i]) < 0) i++;
                        tokens.Add(new Token { text = source.Substring(start, i - start), offset = start });
                    }
                }
                tokens.Add(new Token { text = "", offset = source.Length });
            }

            private bool Is(string text) => !Current.quoted && string.Equals(Current.text, text, StringComparison.OrdinalIgnoreCase);
            private bool Take(string text) { if (!Is(text)) return false; index++; return true; }
            private FormatException Error(string message) => new FormatException($"조건식 {Current.offset + 1}번째 문자: {message}");
            public void RequireEnd() { if (index != tokens.Count - 1) throw Error("예상하지 못한 값 '" + Current.text + "'. 공백이 있는 문자열은 따옴표로 감싸세요."); }
            public Func<ConditionContext, bool> Or()
            {
                var left = And();
                while (Take("OR")) { var a = left; var b = And(); left = c => a(c) || b(c); }
                return left;
            }
            private Func<ConditionContext, bool> And()
            {
                var left = Atom();
                while (Take("AND")) { var a = left; var b = Atom(); left = c => a(c) && b(c); }
                return left;
            }
            private Func<ConditionContext, bool> Atom()
            {
                if (Take("("))
                {
                    if (++depth > 64) throw Error("괄호 중첩은 최대 64단계입니다.");
                    var inner = Or();
                    if (!Take(")")) throw Error("닫는 괄호가 필요합니다.");
                    depth--;
                    return inner;
                }
                if (Is("true") || Is("false")) { bool value = Take("true"); if (!value) index++; return _ => value; }
                var name = ValueToken();
                if (name.quoted || double.TryParse(name.text, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                    throw Error("비교식 왼쪽에는 수치 ID 또는 상태 이름이 필요합니다.");
                if (!Identifiers.Contains(name.text)) Identifiers.Add(name.text);
                string op = Current.text;
                if (Current.quoted || (op != "=" && op != "==" && op != "!=" && op != ">" && op != ">=" && op != "<" && op != "<="))
                    throw Error("비교 연산자 (=, !=, >, >=, <, <=)가 필요합니다.");
                index++;
                var right = ValueToken();
                bool rightVariable = !right.quoted && (right.text.StartsWith("STAT_", StringComparison.Ordinal) || right.text.StartsWith("FLAG_", StringComparison.Ordinal) || right.text.StartsWith("CHOICE_", StringComparison.Ordinal) || right.text == "DAY_END_TIME" || right.text == "META_CLEAR_COUNT" || right.text == "RUN_INDEX");
                if (rightVariable && !Identifiers.Contains(right.text)) Identifiers.Add(right.text);
                return context => {
                    if (!context.TryGet(name.text, out var a)) return false;
                    object b;
                    if (right.quoted) b = right.text;
                    else if (bool.TryParse(right.text, out bool boolean)) b = boolean;
                    else if (double.TryParse(right.text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)) b = number;
                    else if (!context.TryGet(right.text, out b)) { if (rightVariable) return false; b = right.text; }
                    return Compare(a, b, op);
                };
            }
            private Token ValueToken()
            {
                if (!Current.quoted && (Current.text.Length == 0 || Is("AND") || Is("OR") || "()=<>!".IndexOf(Current.text[0]) >= 0))
                    throw Error("값이 필요합니다.");
                return tokens[index++];
            }
        }

        private static bool Number(object value, out double number) => double.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture),
            NumberStyles.Float, CultureInfo.InvariantCulture, out number) && !double.IsNaN(number) && !double.IsInfinity(number);
        private static bool Compare(object a, object b, string op)
        {
            if (a == null || b == null) return false;
            int compare;
            if (Number(a, out double x) && Number(b, out double y)) compare = x.CompareTo(y);
            else if (op == "=" || op == "==" || op == "!=")
            {
                bool equal = a is bool || b is bool
                    ? bool.TryParse(a.ToString(), out bool ab) && bool.TryParse(b.ToString(), out bool bb) && ab == bb
                    : string.Equals(a.ToString(), b.ToString(), StringComparison.Ordinal);
                return op == "!=" ? !equal : equal;
            }
            else return false;
            switch (op) { case "=": case "==": return compare == 0; case "!=": return compare != 0;
                case ">": return compare > 0; case ">=": return compare >= 0; case "<": return compare < 0; case "<=": return compare <= 0; default: return false; }
        }
    }
}
