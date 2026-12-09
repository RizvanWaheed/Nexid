using Nexid.Auth.SharedKernel;

namespace Nexid.AppRegistry.Application.Contracts;

public sealed record PolicyInputContracts(MfaPolicyModeDomain MfaPolicy, List<Guid> MfaGroupIds, LoginMethodsDomain AllowedLoginMethods, bool RequireAssignment, Guid? OwnerUserId,
    bool Enabled, string? LogoUrl, bool RequireConsent = false, string? PrivacyPolicyUrl = null, string? TermsUrl = null);
