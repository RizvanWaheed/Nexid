namespace Nexid.Protocol.LdapServer.Application.Contracts;

/// <summary>The secret is shown once.</summary>
public sealed record ServiceAccountCreatedContracts(ServiceAccountViewContracts Account, string Secret);
