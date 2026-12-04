using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Radius.Application.Features.Admin.AppRadius;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Radius.Api.Endpoints.Admin.AppRadius;

/// <summary>DELETE <c>/api/admin/apps/{appId:guid}/radius/clients/{clientId:guid}</c>: Delete a RADIUS client (NAS).</summary>
public sealed class RemoveClientAppRadius : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/radius");
        group.MapDelete("/clients/{clientId:guid}", (Guid appId, Guid clientId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RemoveClientCommandAppRadius(appId, clientId), ct).ToHttpResultAsync());
    }
}
