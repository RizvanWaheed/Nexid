using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Contracts;

public sealed record UserReportRowContracts(Guid Id, string UserName, string? Email, string DisplayName, UserStatusDomain Status, IdentitySourceDomain Source, AdminRoleDomain AdminRole,
    DateTimeOffset? LastLoginAt, DateTimeOffset CreatedAt);
