using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

/// <summary>One shipped UI language.</summary>
[WireName("LocaleInfo")]
public sealed record LocaleInfoDomain(string Code, string NativeName, string EnglishName, bool RightToLeft = false);

/// <summary>
/// The languages Nexid ships: English (the source language and default) plus the 25 community languages listed by
/// Keycloak (https://www.keycloak.org/translations). Codes are BCP 47; <see cref="Normalize"/> accepts the Java/Keycloak
/// forms too (<c>pt_BR</c>, <c>zh_Hans</c>, <c>zh-CN</c>…).
/// </summary>
[WireName("Locales")]
public static class LocalesDomain
{
    public const string Default = "en";

    public static readonly IReadOnlyList<LocaleInfoDomain> All =
    [
        new("en", "English", "English"),
        new("hy", "Հայերեն", "Armenian"),
        new("ca", "Català", "Catalan"),
        new("zh-Hans", "简体中文", "Chinese (Simplified)"),
        new("zh-Hant", "繁體中文", "Chinese (Traditional)"),
        new("cs", "Čeština", "Czech"),
        new("da", "Dansk", "Danish"),
        new("nl", "Nederlands", "Dutch"),
        new("fr", "Français", "French"),
        new("ka", "ქართული", "Georgian"),
        new("de", "Deutsch", "German"),
        new("el", "Ελληνικά", "Greek"),
        new("hu", "Magyar", "Hungarian"),
        new("id", "Bahasa Indonesia", "Indonesian"),
        new("it", "Italiano", "Italian"),
        new("ja", "日本語", "Japanese"),
        new("fa", "فارسی", "Persian", RightToLeft: true),
        new("pt-BR", "Português (Brasil)", "Portuguese (Brazil)"),
        new("ro", "Română", "Romanian"),
        new("ru", "Русский", "Russian"),
        new("sl", "Slovenščina", "Slovenian"),
        new("es", "Español", "Spanish"),
        new("sv", "Svenska", "Swedish"),
        new("tr", "Türkçe", "Turkish"),
        new("uk", "Українська", "Ukrainian"),
        new("vi", "Tiếng Việt", "Vietnamese"),
    ];

    public static readonly IReadOnlyList<string> Codes = All.Select(l => l.Code).ToArray();

    private static readonly Dictionary<string, string> ByKey = BuildIndex();

    private static Dictionary<string, string> BuildIndex()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var l in All) map[l.Code] = l.Code;
        foreach (var (alias, code) in new[]
        {
            ("zh", "zh-Hans"), ("zh-CN", "zh-Hans"), ("zh-SG", "zh-Hans"), ("zh-Hans-CN", "zh-Hans"),
            ("zh-TW", "zh-Hant"), ("zh-HK", "zh-Hant"), ("zh-MO", "zh-Hant"), ("zh-Hant-TW", "zh-Hant"),
            ("pt", "pt-BR"), ("pt-PT", "pt-BR"), ("in", "id"),
        }) map[alias] = code;
        return map;
    }

    /// <summary>Canonical shipped code for a requested tag (exact, alias, then base language), or null.</summary>
    public static string? Normalize(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return null;
        var t = tag.Trim().Replace('_', '-');
        if (ByKey.TryGetValue(t, out var code)) return code;
        var dash = t.IndexOf('-');
        return dash > 0 && ByKey.TryGetValue(t[..dash], out code) ? code : null;
    }

    public static bool IsShipped(string? code) => code is not null && Codes.Contains(code, StringComparer.Ordinal);
}
