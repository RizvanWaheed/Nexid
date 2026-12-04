using System.Globalization;
using System.Text.Json;

namespace Nexid.Authz.Expressions;

/// <summary>
/// Runtime values: <c>null</c>, <see cref="bool"/>, <see cref="decimal"/>, <see cref="string"/>,
/// <see cref="DateTimeOffset"/>, <see cref="TimeSpan"/>, <see cref="IReadOnlyList{T}"/> of values and
/// <see cref="IReadOnlyDictionary{TKey,TValue}"/> of string to value. JSON input is converted with <see cref="FromJson"/>.
/// </summary>
public static class Values
{
    public static object? FromJson(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().ToDictionary(p => p.Name, p => FromJson(p.Value), StringComparer.Ordinal),
        JsonValueKind.Array => element.EnumerateArray().Select(FromJson).ToList(),
        JsonValueKind.String => element.GetString(),
        JsonValueKind.Number => element.TryGetDecimal(out var d) ? d : (decimal)Math.Clamp(element.GetDouble(), (double)decimal.MinValue, (double)decimal.MaxValue),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => null,
    };

    public static IReadOnlyDictionary<string, object?> FromJson(IReadOnlyDictionary<string, JsonElement>? properties) =>
        properties is null
            ? new Dictionary<string, object?>(StringComparer.Ordinal)
            : properties.ToDictionary(p => p.Key, p => FromJson(p.Value), StringComparer.Ordinal);

    /// <summary>Normalises CLR values handed in by callers (ints, lists of strings, …) to runtime values.</summary>
    public static object? From(object? value) => value switch
    {
        null => null,
        bool or decimal or string or DateTimeOffset or TimeSpan => value,
        int i => (decimal)i,
        long l => (decimal)l,
        double d => (decimal)d,
        float f => (decimal)f,
        DateTime dt => new DateTimeOffset(dt.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(dt, DateTimeKind.Utc) : dt),
        Guid g => g.ToString(),
        JsonElement je => FromJson(je),
        IReadOnlyDictionary<string, object?> map => map,
        System.Collections.IDictionary dict => dict.Keys.Cast<object>().ToDictionary(k => Convert.ToString(k, CultureInfo.InvariantCulture)!, k => From(dict[k]), StringComparer.Ordinal),
        System.Collections.IEnumerable items => items.Cast<object?>().Select(From).ToList(),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture),
    };

    public static string TypeName(object? value) => value switch
    {
        null => "null",
        bool => "bool",
        decimal => "number",
        string => "string",
        DateTimeOffset => "timestamp",
        TimeSpan => "duration",
        IReadOnlyDictionary<string, object?> => "map",
        IReadOnlyList<object?> => "list",
        _ => value.GetType().Name,
    };

    public static string Display(object? value) => value switch
    {
        null => "null",
        string s => $"'{s}'",
        bool b => b ? "true" : "false",
        decimal d => d.ToString(CultureInfo.InvariantCulture),
        DateTimeOffset t => t.ToString("O", CultureInfo.InvariantCulture),
        TimeSpan ts => ts.ToString("c", CultureInfo.InvariantCulture),
        IReadOnlyList<object?> l => "[" + string.Join(", ", l.Take(10).Select(Display)) + (l.Count > 10 ? ", …" : "") + "]",
        IReadOnlyDictionary<string, object?> m => "{" + string.Join(", ", m.Take(10).Select(kv => $"{kv.Key}: {Display(kv.Value)}")) + (m.Count > 10 ? ", …" : "") + "}",
        _ => value.ToString() ?? "",
    };

    public static bool AreEqual(object? a, object? b) => (a, b) switch
    {
        (null, null) => true,
        (null, _) or (_, null) => false,
        (decimal x, decimal y) => x == y,
        (string x, string y) => string.Equals(x, y, StringComparison.Ordinal),
        (bool x, bool y) => x == y,
        (DateTimeOffset x, DateTimeOffset y) => x == y,
        (TimeSpan x, TimeSpan y) => x == y,
        (IReadOnlyList<object?> x, IReadOnlyList<object?> y) => x.Count == y.Count && x.Zip(y).All(p => AreEqual(p.First, p.Second)),
        (IReadOnlyDictionary<string, object?> x, IReadOnlyDictionary<string, object?> y) =>
            x.Count == y.Count && x.All(kv => y.TryGetValue(kv.Key, out var v) && AreEqual(kv.Value, v)),
        _ => false,
    };
}

/// <summary>Marker for "the attribute is not there" (distinct from a present null).</summary>
internal sealed class Missing
{
    public static readonly Missing Instance = new();
    private Missing() { }
}
