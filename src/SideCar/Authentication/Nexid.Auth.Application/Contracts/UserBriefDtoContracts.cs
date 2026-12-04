using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Contracts;

public sealed record UserBriefDtoContracts(Guid Id, string UserName, string DisplayName, string? Email, string? Department, UserStatusDomain Status, DateTimeOffset? LastLoginAt);
