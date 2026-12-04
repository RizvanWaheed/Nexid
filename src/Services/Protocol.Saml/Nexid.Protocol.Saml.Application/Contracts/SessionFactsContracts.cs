namespace Nexid.Protocol.Saml.Application.Contracts;

public sealed record SessionFactsContracts(Guid UserId, Guid? TenantId, bool ActingOnChildTenant, Guid? SessionId, IReadOnlyList<string> Amr, DateTimeOffset? AuthTime);
