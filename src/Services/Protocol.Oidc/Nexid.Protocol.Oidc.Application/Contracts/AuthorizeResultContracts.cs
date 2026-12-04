using Nexid.Auth.Contracts;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Oidc.Domain;

namespace Nexid.Protocol.Oidc.Application.Contracts;

public sealed record AuthorizeResultContracts(AuthorizeVerdict Verdict, TenantInfoTenancy? Tenant, ApplicationInfoDtoContracts? Application, AppPolicyDecisionContracts? Decision,
    string? Error = null, string? ErrorDescription = null)
{
    public static AuthorizeResultContracts Denied(string error, string description, TenantInfoTenancy? tenant = null, ApplicationInfoDtoContracts? app = null) =>
        new(AuthorizeVerdict.Deny, tenant, app, null, error, description);
}
