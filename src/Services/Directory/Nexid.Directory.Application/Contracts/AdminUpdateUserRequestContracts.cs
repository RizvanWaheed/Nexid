using Nexid.Auth.SharedKernel;

namespace Nexid.Directory.Application.Contracts;

public sealed record AdminUpdateUserRequestContracts(string? DisplayName, string? GivenName, string? FamilyName, string? Department, string? JobTitle,
    string? PhoneNumber, Guid? ManagerId, AdminRoleDomain AdminRole, bool EmailConfirmed);
