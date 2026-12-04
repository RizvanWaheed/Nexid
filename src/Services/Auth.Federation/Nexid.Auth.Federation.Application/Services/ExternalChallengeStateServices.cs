namespace Nexid.Auth.Federation.Application.Services;

/// <summary>Correlation state kept in an encrypted, short-lived cookie between challenge and callback.</summary>
public sealed record ExternalChallengeStateServices(Guid ProviderId, Guid TenantId, string State, string CodeVerifier, string Nonce, string ReturnUrl, string Mode,
    Guid? LinkUserId, DateTimeOffset ExpiresAt);
