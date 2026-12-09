using Nexid.Auth.Tenancy;
using TenantEntity = Nexid.Tenant.Domain.Tenant;

namespace Nexid.Tenant.Application.Services;

public static class TenantMapperServices
{
    public static TenantInfoTenancy ToInfo(this TenantEntity t) =>
        new(t.Id, t.Slug, t.Name, t.ParentTenantId, t.Plan, t.Status, t.Branding, t.PasswordPolicy, t.SessionPolicy, t.Registration, t.Languages, t.SignInMethodsPolicy, t.Residency);
}
