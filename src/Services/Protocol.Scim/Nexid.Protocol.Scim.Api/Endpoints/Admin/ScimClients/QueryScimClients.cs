using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Scim.Application.Features.Admin.ScimClients;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Scim.Api.Endpoints.Admin.ScimClients;

/// <summary>GET <c>/api/admin/scim/clients</c>: List SCIM clients.</summary>
public sealed class QueryScimClients : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/scim/clients");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryScimClients(), ct));
    }
}
