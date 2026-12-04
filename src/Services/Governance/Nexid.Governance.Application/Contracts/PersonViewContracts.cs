using Nexid.Auth.SharedKernel;

namespace Nexid.Governance.Application.Contracts;

public sealed record PersonViewContracts(Guid Id, string UserName, string DisplayName, string? Department, UserStatusDomain Status, DateTimeOffset? LastLoginAt);
