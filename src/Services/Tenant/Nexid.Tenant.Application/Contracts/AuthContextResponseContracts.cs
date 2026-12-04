using Nexid.Auth.SharedKernel;
using Nexid.Tenant.Domain;

namespace Nexid.Tenant.Application.Contracts;

public sealed record AuthContextResponseContracts(AuthTenantViewContracts Tenant, TenantBrandingDomain Branding, LoginMethodsViewContracts Methods, bool SelfRegistration,
    PasswordPolicyViewContracts PasswordPolicy, AuthApplicationViewContracts? Application, bool Authenticated,
    AuthLocalizationViewContracts Localization);
