namespace Nexid.Protocol.Oidc.Domain;

/// <summary>acr_values (OIDC Core §3.1.2.1) that request multi-factor authentication.</summary>
public static class AcrPolicy
{
    public static bool RequestMfa(string? acrValues) =>
        (acrValues ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Any(v => v is "mfa" or "urn:nexid:mfa" or "http://schemas.openid.net/pape/policies/2007/06/multi-factor");
}
