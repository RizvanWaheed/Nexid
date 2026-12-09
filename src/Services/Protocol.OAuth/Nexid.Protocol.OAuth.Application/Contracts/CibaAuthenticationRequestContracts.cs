namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>A backchannel authentication request (CIBA Core §7.1) as posted to <c>/connect/ciba</c>, with the client's credentials.</summary>
public sealed record CibaAuthenticationRequestContracts(
    string? ClientId,
    string? ClientSecret,
    string? Scope,
    string? ClientNotificationToken,
    string? AcrValues,
    string? LoginHintToken,
    string? IdTokenHint,
    string? LoginHint,
    string? BindingMessage,
    string? UserCode,
    string? RequestedExpiry,
    string? Request,
    IReadOnlyList<string> Resources);
