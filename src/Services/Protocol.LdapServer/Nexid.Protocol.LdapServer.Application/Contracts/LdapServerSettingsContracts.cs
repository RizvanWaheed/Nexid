namespace Nexid.Protocol.LdapServer.Application.Contracts;

/// <param name="RequireSecureBind">Reject simple binds on connections without TLS (confidentialityRequired).</param>
public sealed record LdapServerSettingsContracts(bool RequireSecureBind, int MaxSizeLimit, int CacheSeconds, bool TlsAvailable, string PublicHost, int? PlainPort, int? TlsPort);
