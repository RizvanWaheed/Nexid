namespace Nexid.Protocol.LdapServer.Application.Contracts;

public sealed record LdapApplicationViewContracts(Guid ApplicationId, LdapApplicationInputContracts Settings, IReadOnlyList<ServiceAccountViewContracts> ServiceAccounts, LdapConnectionInfoContracts Connection,
    IReadOnlyList<string> AvailableAttributes);
