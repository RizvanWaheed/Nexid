namespace Nexid.Tenant.Application.Contracts;

/// <summary>Languages the sign-in pages offer: the tenant default and the effective supported list (never empty).</summary>
public sealed record AuthLocalizationViewContracts(string DefaultLocale, IReadOnlyList<string> SupportedLocales);
