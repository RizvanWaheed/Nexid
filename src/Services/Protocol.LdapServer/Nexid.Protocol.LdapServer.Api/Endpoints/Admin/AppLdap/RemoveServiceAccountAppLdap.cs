using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.LdapServer.Application.Features.Admin.AppLdap;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.LdapServer.Api.Endpoints.Admin.AppLdap;

/// <summary>DELETE <c>/api/admin/apps/{appId:guid}/ldap/service-accounts/{accountId:guid}</c>: Delete service account.</summary>
public sealed class RemoveServiceAccountAppLdap : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/ldap");
        group.MapDelete("/service-accounts/{accountId:guid}", (Guid appId, Guid accountId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RemoveServiceAccountCommandAppLdap(appId, accountId), ct).ToHttpResultAsync());
    }
}
