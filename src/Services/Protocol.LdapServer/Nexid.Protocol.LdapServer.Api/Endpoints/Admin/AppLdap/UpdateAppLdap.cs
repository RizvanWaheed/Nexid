using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.LdapServer.Application.Contracts;
using Nexid.Protocol.LdapServer.Application.Features.Admin.AppLdap;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.LdapServer.Api.Endpoints.Admin.AppLdap;

/// <summary>PUT <c>/api/admin/apps/{appId:guid}/ldap</c>: Update LDAP of app.</summary>
public sealed class UpdateAppLdap : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/ldap");
        group.MapPut("/", (Guid appId, LdapApplicationInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandAppLdap(appId, input), ct));
    }
}
