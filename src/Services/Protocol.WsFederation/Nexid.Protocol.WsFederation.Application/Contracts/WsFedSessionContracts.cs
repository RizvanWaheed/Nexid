namespace Nexid.Protocol.WsFederation.Application.Contracts;

public sealed record WsFedSessionContracts(Guid UserId, Guid? TenantId, bool ActingOnChildTenant, Guid? SessionId, IReadOnlyList<string> Amr, DateTimeOffset? AuthTime);
