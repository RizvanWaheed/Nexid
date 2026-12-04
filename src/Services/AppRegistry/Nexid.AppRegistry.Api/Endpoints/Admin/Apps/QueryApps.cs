using Nexid.AppRegistry.Application.Features.Admin.Apps;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Admin.Apps;

/// <summary>GET <c>/api/admin/apps</c>: List applications.</summary>
public sealed class QueryApps : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryApps(), ct));
    }
}
