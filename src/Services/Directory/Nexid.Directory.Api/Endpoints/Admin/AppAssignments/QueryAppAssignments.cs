using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Admin.AppAssignments;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.AppAssignments;

/// <summary>GET <c>/api/admin/apps/{appId:guid}/assignments</c>: List assignments of application.</summary>
public sealed class QueryAppAssignments : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}");
        group.MapGet("/assignments", (Guid appId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryAppAssignments(appId), ct));
    }
}
