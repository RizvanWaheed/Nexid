using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Contracts;

public sealed record CreateUserRequestContracts(
    string Email,
    string? UserName = null,
    string? DisplayName = null,
    string? GivenName = null,
    string? FamilyName = null,
    string? Department = null,
    string? JobTitle = null,
    IdentitySourceDomain Source = IdentitySourceDomain.Local,
    Guid? SourceConnectorId = null,
    string? ExternalId = null,
    bool EmailConfirmed = false,
    AdminRoleDomain AdminRole = AdminRoleDomain.None,
    bool TermsAccepted = false,
    string? PrivacyPolicyVersion = null,
    Guid? DefaultGroupId = null);
