using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.LdapServer.Application.Features.Admin.AppLdap;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.LdapServer.Api.Endpoints.Admin.AppLdap;

/// <summary>POST <c>/api/admin/apps/{appId:guid}/ldap/service-accounts/{accountId:guid}/rotate</c>: Rotate service account.</summary>
public sealed class RotateServiceAccountAppLdap : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/ldap");
        group.MapPost("/service-accounts/{accountId:guid}/rotate", (Guid appId, Guid accountId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RotateServiceAccountCommandAppLdap(appId, accountId), ct));
    }
}
