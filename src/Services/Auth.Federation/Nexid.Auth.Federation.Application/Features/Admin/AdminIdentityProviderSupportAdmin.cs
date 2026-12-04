using Nexid.Auth.Federation.Application.Contracts;
using Nexid.Auth.Federation.Domain;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Federation.Application.Features.Admin;

public static class AdminIdentityProviderSupportAdmin
{
    public static void Validate(ProviderInputContracts input, TenantInfoTenancy tenant)
    {
        if (input.Kind == ExternalProviderKindDomain.Oidc)
        {
            tenant.EnsureFeature(PlanFeatureDomain.FederationConnectors);
            if (!Uri.TryCreate(input.Authority, UriKind.Absolute, out var authority) || authority.Scheme != Uri.UriSchemeHttps)
                throw new DomainValidationExceptionDomain("Enterprise OIDC federation needs an HTTPS issuer URL.");
        }
        if (string.IsNullOrWhiteSpace(input.DisplayName) || string.IsNullOrWhiteSpace(input.ClientId))
            throw new DomainValidationExceptionDomain("Display name and client id are required.");
    }

    public static void Apply(ExternalIdentityProvider p, ProviderInputContracts input, ISecretProtectorSecurity secrets)
    {
        if (input.ClientSecret is { Length: > 0 }) p.ClientSecretProtected = secrets.Protect(input.ClientSecret);
        if (input.ApplePrivateKey is { Length: > 0 }) p.ApplePrivateKeyProtected = secrets.Protect(input.ApplePrivateKey);
        p.Scopes = string.IsNullOrWhiteSpace(input.Scopes) ? null : input.Scopes.Trim();
        p.Authority = string.IsNullOrWhiteSpace(input.Authority) ? null : input.Authority.Trim();
        p.AppleTeamId = input.AppleTeamId?.Trim();
        p.AppleKeyId = input.AppleKeyId?.Trim();
        p.Enabled = input.Enabled;
        p.AutoProvision = input.AutoProvision;
        p.AutoLinkByVerifiedEmail = input.AutoLinkByVerifiedEmail;
        p.DefaultGroupId = input.DefaultGroupId;
    }
}
