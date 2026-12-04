using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Text.Json;
using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Email;

/// <summary>
/// E-mail strings for one language, loaded from the embedded <c>Email/Locales/&lt;code&gt;.json</c> catalogs.
/// Missing keys fall back to English, so a partial catalog is always safe.
/// </summary>
public sealed class EmailTextEmail
{
    private static readonly ConcurrentDictionary<string, EmailTextEmail> Cache = new(StringComparer.Ordinal);
    private static readonly FrozenDictionary<string, string> English = Load(LocalesDomain.Default)
        ?? throw new InvalidOperationException("Embedded e-mail catalog 'en' is missing.");

    private readonly FrozenDictionary<string, string> _strings;

    private EmailTextEmail(string locale, FrozenDictionary<string, string> strings) => (Locale, _strings) = (locale, strings);

    /// <summary>Shipped locale code the strings are in (falls back to <c>en</c>).</summary>
    public string Locale { get; }

    public string this[string key] => _strings.TryGetValue(key, out var v) && v.Length > 0 ? v
        : English.TryGetValue(key, out var en) ? en : throw new KeyNotFoundException($"E-mail string '{key}'.");

    public static EmailTextEmail For(string? locale)
    {
        var code = LocalesDomain.Normalize(locale) ?? LocalesDomain.Default;
        return Cache.GetOrAdd(code, c => Load(c) is { } strings ? new EmailTextEmail(c, strings) : new EmailTextEmail(LocalesDomain.Default, English));
    }

    /// <summary>Keys that a catalog lacks compared with English (used by the coverage test).</summary>
    public static IReadOnlyList<string> MissingKeys(string locale) =>
        Load(locale) is { } s ? English.Keys.Where(k => !s.ContainsKey(k)).Order().ToList() : English.Keys.Order().ToList();

    private static FrozenDictionary<string, string>? Load(string code)
    {
        using var stream = typeof(EmailTextEmail).Assembly.GetManifestResourceStream($"Nexid.Auth.Email.Locales.{code}.json");
        if (stream is null) return null;
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream)!.ToFrozenDictionary(StringComparer.Ordinal);
    }
}
