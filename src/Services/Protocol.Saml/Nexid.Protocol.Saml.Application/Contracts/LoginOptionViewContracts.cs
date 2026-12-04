namespace Nexid.Protocol.Saml.Application.Contracts;

/// <summary>Consumed by the Tenant service's auth-context endpoint (login page buttons).</summary>
public sealed record LoginOptionViewContracts(Guid Id, string DisplayName);
