using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Admin.Groups;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.Groups;

/// <summary>GET <c>/api/admin/groups</c>: List groups.</summary>
public sealed class QueryGroups : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/groups");
        group.MapGet("/", (string? search, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryGroups(search), ct));
    }
}
