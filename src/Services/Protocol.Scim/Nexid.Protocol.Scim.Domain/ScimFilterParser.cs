using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Nexid.Protocol.Scim.Domain;

/// <summary>
/// RFC 7644 §3.4.2.2 filters, restricted to conjunctions ("and") of comparisons — the form provisioning clients use
/// (<c>userName eq "x"</c>, <c>externalId eq "y" and active eq true</c>). "or" and "not" are rejected as invalidFilter.
/// </summary>
public static class ScimFilterParser
{
    private static readonly HashSet<string> Operators = ["eq", "ne", "co", "sw", "ew", "gt", "ge", "lt", "le", "pr"];

    public static IReadOnlyList<ScimComparison> Parse(string? filter)
    {
        if (string.IsNullOrWhiteSpace(filter)) return [];
        if (filter.Length > 2000) throw ScimException.InvalidFilter("The filter is too long.");
        var tokens = Tokenize(filter);
        var result = new List<ScimComparison>();
        var i = 0;
        ParseConjunction(tokens, ref i, result, 0);
        if (i != tokens.Count) throw ScimException.InvalidFilter($"Unexpected '{tokens[i]}'.");
        return result;
    }

    private static void ParseConjunction(List<string> t, ref int i, List<ScimComparison> into, int depth)
    {
        if (depth > 8) throw ScimException.InvalidFilter("The filter is nested too deeply.");
        ParseTerm(t, ref i, into, depth);
        while (i < t.Count && t[i].Equals("and", StringComparison.OrdinalIgnoreCase))
        {
            i++;
            ParseTerm(t, ref i, into, depth);
        }
        if (i < t.Count && (t[i].Equals("or", StringComparison.OrdinalIgnoreCase)))
            throw ScimException.InvalidFilter("'or' filters are not supported.");
    }

    private static void ParseTerm(List<string> t, ref int i, List<ScimComparison> into, int depth)
    {
        if (i >= t.Count) throw ScimException.InvalidFilter("Incomplete filter.");
        if (t[i] == "(")
        {
            i++;
            ParseConjunction(t, ref i, into, depth + 1);
            if (i >= t.Count || t[i] != ")") throw ScimException.InvalidFilter("Missing ')'.");
            i++;
            return;
        }
        if (t[i].Equals("not", StringComparison.OrdinalIgnoreCase)) throw ScimException.InvalidFilter("'not' filters are not supported.");
        var path = t[i++];
        if (i >= t.Count) throw ScimException.InvalidFilter("Missing operator.");
        var op = t[i++].ToLowerInvariant();
        if (!Operators.Contains(op)) throw ScimException.InvalidFilter($"Unknown operator '{op}'.");
        if (op == "pr")
        {
            into.Add(new ScimComparison(path, op, null));
            return;
        }
        if (i >= t.Count) throw ScimException.InvalidFilter("Missing comparison value.");
        into.Add(new ScimComparison(path, op, Literal(t[i++])));
    }

    private static string? Literal(string token)
    {
        if (token.StartsWith('"'))
        {
            try
            {
                return JsonSerializer.Deserialize<string>(token);
            }
            catch (JsonException)
            {
                throw ScimException.InvalidFilter("Invalid string literal.");
            }
        }
        if (token is "true" or "false") return token;
        if (token == "null") return null;
        if (decimal.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out _)) return token;
        throw ScimException.InvalidFilter($"Invalid value '{token}'.");
    }

    private static List<string> Tokenize(string s)
    {
        var tokens = new List<string>();
        var i = 0;
        while (i < s.Length)
        {
            var c = s[i];
            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }
            if (c is '(' or ')')
            {
                tokens.Add(c.ToString());
                i++;
                continue;
            }
            if (c == '"')
            {
                var sb = new StringBuilder("\"");
                i++;
                while (i < s.Length && s[i] != '"')
                {
                    if (s[i] == '\\' && i + 1 < s.Length) sb.Append(s[i++]);
                    sb.Append(s[i++]);
                }
                if (i >= s.Length) throw ScimException.InvalidFilter("Unterminated string.");
                sb.Append('"');
                i++;
                tokens.Add(sb.ToString());
                continue;
            }
            // attribute path, operator or literal; value filters in brackets (emails[type eq "work"].value) stay in one token
            var start = i;
            var bracket = 0;
            while (i < s.Length && (bracket > 0 || !(char.IsWhiteSpace(s[i]) || s[i] is '(' or ')')))
            {
                if (s[i] == '[') bracket++;
                else if (s[i] == ']') bracket--;
                else if (s[i] == '"' && bracket > 0)
                {
                    i++;
                    while (i < s.Length && s[i] != '"') i++;
                }
                i++;
            }
            tokens.Add(s[start..i]);
        }
        return tokens;
    }
}
