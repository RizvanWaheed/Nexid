using Nexid.Common.Cqrs;
using Nexid.Protocol.LdapServer.Application.Services;

namespace Nexid.Protocol.LdapServer.Application.Features.Admin.AppLdap;

/// <summary>Handles <see cref="GetQueryAppLdap"/> (GET <c>/api/admin/apps/{appId:guid}/ldap</c>: Get LDAP settings).</summary>
public sealed class GetQueryHandlerAppLdap(LdapApplicationAdminService svc) : IQueryHandlerCqrs<GetQueryAppLdap, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GetQueryAppLdap query, CancellationToken ct)
    {
        var appId = query.AppId;
        return await svc.GetAsync(appId, ct) is { } view ? OutcomeCqrs.Ok(view) : OutcomeCqrs.NotFound();
    }
}
