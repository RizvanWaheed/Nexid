using Nexid.AppRegistry.Domain;
using Nexid.Auth.SharedKernel;

namespace Nexid.AppRegistry.Application.Contracts;

/// <summary>Protocol settings are served by the protocol service at /api/admin/apps/{id}/{protocol}; roles by the Directory.</summary>
public sealed record AppDetailViewContracts(Guid Id, string DisplayName, string? Description, string? LogoUrl, AppProtocolDomain Protocol, string? ProtocolKey,
    Guid? OwnerUserId, MfaPolicyModeDomain MfaPolicy, IReadOnlyList<Guid> MfaGroupIds, LoginMethodsDomain AllowedLoginMethods, bool RequireAssignment,
    IReadOnlyList<ClaimMapping> ClaimMappings, bool IsReferenceApp, bool Enabled, DateTimeOffset CreatedAt,
    bool RequireConsent, string? PrivacyPolicyUrl, string? TermsUrl, string Source = "admin");
