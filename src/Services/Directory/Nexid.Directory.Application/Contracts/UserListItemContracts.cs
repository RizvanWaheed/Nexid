using Nexid.Auth.SharedKernel;

namespace Nexid.Directory.Application.Contracts;

public sealed record UserListItemContracts(Guid Id, string UserName, string? Email, string? DisplayName, string? Department, UserStatusDomain Status, IdentitySourceDomain Source,
    AdminRoleDomain AdminRole, DateTimeOffset? LastLoginAt, DateTimeOffset CreatedAt);
