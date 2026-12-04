using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.LdapServer.Application.Features.Admin.AppLdap;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.LdapServer.Api.Endpoints.Admin.AppLdap;

/// <summary>GET <c>/api/admin/apps/{appId:guid}/ldap</c>: Get LDAP settings.</summary>
public sealed class GetAppLdap : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/ldap");
        group.MapGet("/", (Guid appId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetQueryAppLdap(appId), ct).ToHttpResultAsync());
    }
}
