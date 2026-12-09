using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Contracts;

/// <summary>Protocol-neutral view of a registered application (App Registry service).</summary>
public sealed record ApplicationInfoDtoContracts(Guid Id, Guid TenantId, string DisplayName, string? LogoUrl, AppProtocolDomain Protocol, string? ProtocolKey,
    LoginMethodsDomain AllowedLoginMethods, MfaPolicyModeDomain MfaPolicy, bool Enabled, bool RequireAssignment = false,
    bool RequireConsent = false, string? PrivacyPolicyUrl = null, string? TermsUrl = null);
