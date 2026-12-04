namespace Nexid.Protocol.Oidc.Application.Contracts;

/// <summary>The browser session as seen by the gateway (internal context token).</summary>
public sealed record SessionFactsContracts(Guid UserId, Guid? TenantId, bool ActingOnChildTenant, Guid? SessionId, IReadOnlyList<string> Amr, DateTimeOffset? AuthTime);
