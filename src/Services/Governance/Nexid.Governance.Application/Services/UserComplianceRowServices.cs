using Nexid.Auth.SharedKernel;

namespace Nexid.Governance.Application.Services;

public sealed record UserComplianceRowServices(Guid Id, string? UserName, string? Email, string? DisplayName, UserStatusDomain Status, IdentitySourceDomain Source, AdminRoleDomain AdminRole,
    bool MfaEnrolled, DateTimeOffset? LastLoginAt, DateTimeOffset CreatedAt);
