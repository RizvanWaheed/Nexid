namespace Nexid.Protocol.LdapServer.Application.Contracts;

public sealed record ServiceAccountViewContracts(Guid Id, string Name, string BindDn, bool Enabled, DateTimeOffset CreatedAt, DateTimeOffset? LastUsedAt);
