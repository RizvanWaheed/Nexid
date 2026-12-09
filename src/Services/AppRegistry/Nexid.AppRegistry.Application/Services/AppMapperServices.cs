using Nexid.AppRegistry.Domain;
using Nexid.Auth.Contracts;

namespace Nexid.AppRegistry.Application.Services;

public static class AppMapperServices
{
    public static ApplicationInfoDtoContracts ToInfo(this RegisteredApp a) =>
        new(a.Id, a.TenantId, a.DisplayName, a.LogoUrl, a.Protocol, a.ProtocolKey, a.AllowedLoginMethods, a.MfaPolicy, a.IsReady, a.RequireAssignment,
            a.RequireConsent, a.PrivacyPolicyUrl, a.TermsUrl);
}
