using Nexid.Auth.Ldap.Application.Contracts;
using Nexid.Auth.Ldap.Application.Features.Admin.LdapConnectors;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Ldap.Api.Endpoints.Admin.LdapConnectors;

/// <summary>POST <c>/api/admin/ldap</c>: Create LDAP connector.</summary>
public sealed class CreateLdapConnectors : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/ldap");
        group.MapPost("/", (LdapConnectorInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandLdapConnectors(input), ct).ToHttpResultAsync());
    }
}
