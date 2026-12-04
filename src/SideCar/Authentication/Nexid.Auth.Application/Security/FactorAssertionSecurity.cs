namespace Nexid.Auth.Security;

/// <summary>Validated content of a factor assertion.</summary>
public sealed record FactorAssertionSecurity(string Issuer, string TokenId, Guid UserId, Guid TenantId, IReadOnlyList<string> Amr, AssertionStageSecurity Stage, Guid? PendingId, DateTimeOffset ExpiresAt);
