using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

/// <summary>
/// Languages a tenant offers on its sign-in pages, account console, admin console and e-mails.
/// An empty <see cref="SupportedLocales"/> list offers every language Nexid ships (see <see cref="LocalesDomain"/>).
/// </summary>
[WireName("LocalizationPolicy")]
public sealed class LocalizationPolicyDomain
{
    /// <summary>Language used when neither the request, the user's profile nor the browser selects a supported one.</summary>
    public string DefaultLocale { get; set; } = LocalesDomain.Default;

    /// <summary>Locale codes offered to users (<c>en</c>, <c>de</c>, <c>pt-BR</c>…); empty = all.</summary>
    public List<string> SupportedLocales { get; set; } = [];

    /// <summary>The effective list: the configured codes, or every shipped locale when none are configured.</summary>
    public IReadOnlyList<string> Effective() => SupportedLocales.Count == 0 ? LocalesDomain.Codes : SupportedLocales;

    /// <summary>Copy with the effective list spelled out and a default that is guaranteed to be in it (for clients).</summary>
    public LocalizationPolicyDomain Normalized() => new() { DefaultLocale = Resolve(DefaultLocale), SupportedLocales = [.. Effective()] };

    /// <summary>Best supported locale for an ordered list of preferences (<c>ui_locales</c>, profile, Accept-Language).</summary>
    public string Resolve(params string?[] preferences)
    {
        var allowed = Effective();
        foreach (var preference in preferences)
        {
            if (string.IsNullOrWhiteSpace(preference)) continue;
            foreach (var candidate in preference.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var code = LocalesDomain.Normalize(candidate.Split(';')[0]);
                if (code is not null && allowed.Contains(code, StringComparer.Ordinal)) return code;
            }
        }
        return allowed.Contains(DefaultLocale, StringComparer.Ordinal) ? DefaultLocale : allowed[0];
    }
}
