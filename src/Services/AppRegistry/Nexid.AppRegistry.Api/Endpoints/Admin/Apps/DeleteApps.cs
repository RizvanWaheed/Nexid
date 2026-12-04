using Nexid.AppRegistry.Application.Features.Admin.Apps;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Admin.Apps;

/// <summary>DELETE <c>/api/admin/apps/{id:guid}</c>: Delete application.</summary>
public sealed class DeleteApps : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps");
        group.MapDelete("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteCommandApps(id), ct).ToHttpResultAsync());
    }
}
