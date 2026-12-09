namespace Nexid.Auth.Otp.Application.Contracts;

/// <param name="Choices">Three numbers to pick from (number matching), or null: approve or deny only.</param>
public sealed record DeviceChallengeViewContracts(Guid Id, IReadOnlyList<int>? Choices, string? IpAddress, string? UserAgent, string Organisation, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt);
