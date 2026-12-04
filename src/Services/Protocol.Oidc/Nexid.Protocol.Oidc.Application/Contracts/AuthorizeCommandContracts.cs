namespace Nexid.Protocol.Oidc.Application.Contracts;

/// <summary>Protocol-independent facts of an OpenID Connect authentication request.</summary>
public sealed record AuthorizeCommandContracts(string? ClientId, IReadOnlyList<string> Scopes, bool PromptLogin, bool PromptNone, long? MaxAge, string? AcrValues,
    SessionFactsContracts? Session);
