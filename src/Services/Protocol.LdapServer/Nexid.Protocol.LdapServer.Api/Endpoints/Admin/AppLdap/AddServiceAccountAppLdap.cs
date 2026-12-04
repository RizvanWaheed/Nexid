using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.LdapServer.Application.Contracts;
using Nexid.Protocol.LdapServer.Application.Features.Admin.AppLdap;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.LdapServer.Api.Endpoints.Admin.AppLdap;

/// <summary>POST <c>/api/admin/apps/{appId:guid}/ldap/service-accounts</c>: Create service account.</summary>
public sealed class AddServiceAccountAppLdap : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/ldap");
        group.MapPost("/service-accounts", (Guid appId, ServiceAccountInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new AddServiceAccountCommandAppLdap(appId, input), ct).ToHttpResultAsync());
    }
}
