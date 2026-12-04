using Nexid.AppRegistry.Application.Features.Admin.Apps;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Admin.Apps;

/// <summary>GET <c>/api/admin/apps/{id:guid}</c>: Get application.</summary>
public sealed class GetByIdApps : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps");
        group.MapGet("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetByIdQueryApps(id), ct));
    }
}
