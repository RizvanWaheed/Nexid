namespace Nexid.Protocol.Radius.Application.Contracts;

/// <summary>A decoded PAP Access-Request (the password already decrypted with the shared secret).</summary>
public sealed record RadiusAccessRequestContracts(string UserName, string Password, byte[]? State, string? NasIdentifier, string? CallingStationId, string RemoteAddress);
