using Nexid.Auth.Ldap.Application.Features.Admin.LdapConnectors;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Ldap.Api.Endpoints.Admin.LdapConnectors;

/// <summary>DELETE <c>/api/admin/ldap/{id:guid}</c>: Delete LDAP connector.</summary>
public sealed class DeleteLdapConnectors : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/ldap");
        group.MapDelete("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteCommandLdapConnectors(id), ct).ToHttpResultAsync());
    }
}
