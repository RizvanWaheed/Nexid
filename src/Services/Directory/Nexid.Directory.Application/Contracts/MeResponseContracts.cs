using Nexid.Auth.SharedKernel;

namespace Nexid.Directory.Application.Contracts;

public sealed record MeResponseContracts(Guid Id, string UserName, string? Email, bool EmailConfirmed, string? PhoneNumber, string DisplayName, string? GivenName,
    string? FamilyName, string? Locale, string? Department, string? JobTitle, IdentitySourceDomain Source, AdminRoleDomain AdminRole, DateTimeOffset CreatedAt,
    DateTimeOffset? LastLoginAt, IReadOnlyList<string> Amr, MeTenantViewContracts Tenant);
