using Nexid.Auth.Ldap.Application.Features.Admin.LdapConnectors;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Ldap.Api.Endpoints.Admin.LdapConnectors;

/// <summary>POST <c>/api/admin/ldap/{id:guid}/test</c>: Test the connection.</summary>
public sealed class TestLdapConnectors : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/ldap");
        group.MapPost("/{id:guid}/test", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new TestCommandLdapConnectors(id), ct));
    }
}
