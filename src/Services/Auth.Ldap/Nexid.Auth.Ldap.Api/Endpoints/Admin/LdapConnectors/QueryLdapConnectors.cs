using Nexid.Auth.Ldap.Application.Features.Admin.LdapConnectors;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Ldap.Api.Endpoints.Admin.LdapConnectors;

/// <summary>GET <c>/api/admin/ldap</c>: List LDAP connectors.</summary>
public sealed class QueryLdapConnectors : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/ldap");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryLdapConnectors(), ct));
    }
}
