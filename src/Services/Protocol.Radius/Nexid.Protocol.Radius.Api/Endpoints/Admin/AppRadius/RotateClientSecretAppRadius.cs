using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Radius.Application.Features.Admin.AppRadius;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Radius.Api.Endpoints.Admin.AppRadius;

/// <summary>POST <c>/api/admin/apps/{appId:guid}/radius/clients/{clientId:guid}/rotate-secret</c>: Rotate a RADIUS shared secret.</summary>
public sealed class RotateClientSecretAppRadius : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/radius");
        group.MapPost("/clients/{clientId:guid}/rotate-secret", (Guid appId, Guid clientId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RotateClientSecretCommandAppRadius(appId, clientId), ct));
    }
}
