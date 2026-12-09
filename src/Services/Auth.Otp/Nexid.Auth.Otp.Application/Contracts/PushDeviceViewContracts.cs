namespace Nexid.Auth.Otp.Application.Contracts;

public sealed record PushDeviceViewContracts(Guid Id, string Name, string Platform, DateTimeOffset CreatedAt, DateTimeOffset? LastUsedAt);
