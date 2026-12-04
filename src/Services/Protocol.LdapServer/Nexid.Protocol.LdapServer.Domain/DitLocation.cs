namespace Nexid.Protocol.LdapServer.Domain;

public sealed record DitLocation(DitNodeKind Kind, string? Tenant = null, string? Organization = null, string? Leaf = null);
