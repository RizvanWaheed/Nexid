using Nexid.Auth.Ldap.Application.Contracts;
using Nexid.Auth.Ldap.Application.Features.Admin.LdapConnectors;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Ldap.Api.Endpoints.Admin.LdapConnectors;

/// <summary>PUT <c>/api/admin/ldap/{id:guid}</c>: Update LDAP connector.</summary>
public sealed class UpdateLdapConnectors : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/ldap");
        group.MapPut("/{id:guid}", (Guid id, LdapConnectorInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandLdapConnectors(id, input), ct).ToHttpResultAsync());
    }
}
