using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Contracts;

public sealed record UserDtoContracts(
    Guid Id,
    Guid TenantId,
    string UserName,
    string? Email,
    bool EmailConfirmed,
    string? PhoneNumber,
    string DisplayName,
    string? GivenName,
    string? FamilyName,
    string? Department,
    string? JobTitle,
    string? Locale,
    UserStatusDomain Status,
    IdentitySourceDomain Source,
    Guid? SourceConnectorId,
    string? ExternalId,
    AdminRoleDomain AdminRole,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastLoginAt,
    bool Pseudonymized);
