using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace Nexid.Authz.Expressions;

/// <summary>Built-in functions. Every function is also callable as a method on its first argument (<c>x.size()</c>).</summary>
internal static class Functions
{
    /// <summary>Name → (minimum, maximum) arity; checked when the expression is compiled.</summary>
    public static readonly IReadOnlyDictionary<string, (int Min, int Max)> Arity = new Dictionary<string, (int, int)>(StringComparer.Ordinal)
    {
        ["has"] = (1, 1),
        ["coalesce"] = (1, 8),
        ["size"] = (1, 1),
        ["contains"] = (2, 2),
        ["containsAny"] = (2, 2),
        ["containsAll"] = (2, 2),
        ["startsWith"] = (2, 2),
        ["endsWith"] = (2, 2),
        ["matches"] = (2, 2),
        ["lower"] = (1, 1),
        ["upper"] = (1, 1),
        ["trim"] = (1, 1),
        ["split"] = (2, 2),
        ["string"] = (1, 1),
        ["number"] = (1, 1),
        ["now"] = (0, 0),
        ["timestamp"] = (1, 1),
        ["duration"] = (1, 1),
        ["hour"] = (1, 2),
        ["dayOfWeek"] = (1, 2),
        ["date"] = (1, 2),
        ["ipInRange"] = (2, 2),
        ["min"] = (1, 1),
        ["max"] = (1, 1),
    };

    public static object? Invoke(Evaluator e, CallNode call)
    {
        var name = call.Name;
        var args = call.Arguments;

        // Lazy functions: they decide themselves how to treat missing attributes.
        switch (name)
        {
            case "has":
                try { return e.Evaluate(args[0]) is not Missing; }
                catch (EvaluationException) { return false; }
            case "coalesce":
                foreach (var arg in args)
                {
                    object? value;
                    try { value = e.Evaluate(arg); }
                    catch (EvaluationException) { continue; }
                    if (value is not (Missing or null)) return value;
                }
                return null;
        }

        var v = args.Select(a => Evaluator.Present(e.Evaluate(a), a)).ToArray();
        return name switch
        {
            "size" => v[0] switch
            {
                string s => (decimal)s.Length,
                IReadOnlyList<object?> l => (decimal)l.Count,
                IReadOnlyDictionary<string, object?> m => (decimal)m.Count,
                _ => throw new EvaluationException($"size() needs a string, list or map, not {Values.TypeName(v[0])}."),
            },
            "contains" => v[0] switch
            {
                string s => s.Contains(Evaluator.Text(v[1], name), StringComparison.Ordinal),
                IReadOnlyList<object?> l => l.Any(x => Values.AreEqual(x, v[1])),
                IReadOnlyDictionary<string, object?> m => m.ContainsKey(Evaluator.Text(v[1], name)),
                _ => throw new EvaluationException($"contains() needs a string, list or map, not {Values.TypeName(v[0])}."),
            },
            "containsAny" => Evaluator.List(v[1], name).Any(x => Evaluator.List(v[0], name).Any(y => Values.AreEqual(x, y))),
            "containsAll" => Evaluator.List(v[1], name).All(x => Evaluator.List(v[0], name).Any(y => Values.AreEqual(x, y))),
            "startsWith" => Evaluator.Text(v[0], name).StartsWith(Evaluator.Text(v[1], name), StringComparison.Ordinal),
            "endsWith" => Evaluator.Text(v[0], name).EndsWith(Evaluator.Text(v[1], name), StringComparison.Ordinal),
            "matches" => Matches(Evaluator.Text(v[0], name), Evaluator.Text(v[1], name)),
            "lower" => Evaluator.Text(v[0], name).ToLowerInvariant(),
            "upper" => Evaluator.Text(v[0], name).ToUpperInvariant(),
            "trim" => Evaluator.Text(v[0], name).Trim(),
            "split" => Evaluator.Text(v[0], name).Split(Evaluator.Text(v[1], name)).Select(x => (object?)x).ToList(),
            "string" => v[0] switch
            {
                null => "null",
                string s => s,
                _ => Values.Display(v[0]).Trim('\''),
            },
            "number" => v[0] switch
            {
                decimal d => d,
                string s when decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) => d,
                bool b => b ? 1m : 0m,
                _ => throw new EvaluationException($"number() cannot convert {Values.Display(v[0])}."),
            },
            "now" => e.Context.Now,
            "timestamp" => Evaluator.Time(v[0], name),
            "duration" => ParseDuration(Evaluator.Text(v[0], name)),
            "hour" => (decimal)InZone(Evaluator.Time(v[0], name), v.Length > 1 ? Evaluator.Text(v[1], name) : null).Hour,
            // ISO 8601: Monday = 1 … Sunday = 7.
            "dayOfWeek" => (decimal)(((int)InZone(Evaluator.Time(v[0], name), v.Length > 1 ? Evaluator.Text(v[1], name) : null).DayOfWeek + 6) % 7 + 1),
            "date" => InZone(Evaluator.Time(v[0], name), v.Length > 1 ? Evaluator.Text(v[1], name) : null).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            "ipInRange" => InRange(Evaluator.Ip(v[0], name), Evaluator.Text(v[1], name)),
            "min" => Evaluator.List(v[0], name).Count == 0 ? throw new EvaluationException("min() of an empty list.") : Evaluator.List(v[0], name).Select(x => Evaluator.Number(x, name)).Min(),
            "max" => Evaluator.List(v[0], name).Count == 0 ? throw new EvaluationException("max() of an empty list.") : Evaluator.List(v[0], name).Select(x => Evaluator.Number(x, name)).Max(),
            _ => throw new EvaluationException($"Unknown function {name}()."),
        };
    }

    private static bool Matches(string input, string pattern)
    {
        if (input.Length > 10_000) throw new EvaluationException("matches() input is too long.");
        try { return Evaluator.Regex(pattern).IsMatch(input); }
        catch (RegexMatchTimeoutException) { throw new EvaluationException("matches() timed out."); }
    }

    private static DateTimeOffset InZone(DateTimeOffset time, string? zone)
    {
        if (zone is null) return time.ToUniversalTime();
        try { return TimeZoneInfo.ConvertTime(time, TimeZoneInfo.FindSystemTimeZoneById(zone)); }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            throw new EvaluationException($"Unknown time zone '{zone}'.");
        }
    }

    private static bool InRange(IPAddress ip, string cidr)
    {
        if (!IPNetwork.TryParse(cidr, out var network)) throw new EvaluationException($"'{cidr}' is not a CIDR range.");
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        return network.Contains(ip);
    }

    /// <summary><c>90s</c>, <c>15m</c>, <c>8h</c>, <c>30d</c>, combinable (<c>1h30m</c>), or ISO <c>hh:mm:ss</c>.</summary>
    internal static TimeSpan ParseDuration(string text)
    {
        if (TimeSpan.TryParse(text, CultureInfo.InvariantCulture, out var exact) && text.Contains(':')) return exact;
        var m = Regex.Match(text, @"^\s*(?:(\d+)d)?\s*(?:(\d+)h)?\s*(?:(\d+)m)?\s*(?:(\d+)s)?\s*$", RegexOptions.CultureInvariant, Evaluator.RegexTimeout);
        if (!m.Success || text.Trim().Length == 0) throw new EvaluationException($"'{text}' is not a duration (e.g. 15m, 8h, 1h30m, 30d).");
        int Part(int i) => m.Groups[i].Success ? int.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture) : 0;
        return new TimeSpan(Part(1), Part(2), Part(3), Part(4));
    }
}
