namespace Nexid.Protocol.Oidc.Application.Contracts;

/// <summary>An API (RFC 8707 resource) an application asks to reach: its identifier and the name the organisation gave it.</summary>
public sealed record ConsentResourceViewContracts(string Identifier, string? Name);
