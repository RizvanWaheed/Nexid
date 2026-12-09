namespace Nexid.Tenant.Application.Contracts;

/// <param name="RecordName">DNS name of the TXT record to create.</param>
/// <param name="RecordValue">Its value.</param>
/// <param name="Active">Used at sign-in (verified, or verification not required).</param>
public sealed record DomainRouteViewContracts(Guid Id, string Domain, bool IncludeSubdomains, string ProviderKind, Guid ProviderId, string ProviderName, bool ForceSso,
    DateTimeOffset? VerifiedAt, DateTimeOffset? LastCheckedAt, string RecordName, string RecordValue, bool Active);
