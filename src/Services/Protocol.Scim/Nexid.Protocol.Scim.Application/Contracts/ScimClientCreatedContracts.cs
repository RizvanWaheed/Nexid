namespace Nexid.Protocol.Scim.Application.Contracts;

/// <summary>The bearer token is shown once.</summary>
public sealed record ScimClientCreatedContracts(ScimClientViewContracts Client, string Token);
