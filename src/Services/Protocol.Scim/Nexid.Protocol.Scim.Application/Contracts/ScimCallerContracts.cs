namespace Nexid.Protocol.Scim.Application.Contracts;

/// <summary>The authenticated provisioning client of the current request.</summary>
public sealed record ScimCallerContracts(Guid ClientId, Guid TenantId, string TenantSlug, string BaseUrl);
