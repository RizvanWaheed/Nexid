namespace Nexid.Protocol.Saml.Application.Contracts;

/// <summary>Outstanding AuthnRequest of the SP role, kept in an encrypted cookie until the IdP posts back.</summary>
public sealed record SpChallengeStateContracts(Guid TenantId, Guid IdentityProviderId, string RequestId, string ReturnUrl, DateTimeOffset ExpiresAt);
