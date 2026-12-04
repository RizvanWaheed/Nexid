using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Radius.Application.Contracts;
using Nexid.Protocol.Radius.Application.Features.Admin.AppRadius;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Radius.Api.Endpoints.Admin.AppRadius;

/// <summary>PUT <c>/api/admin/apps/{appId:guid}/radius/clients/{clientId:guid}</c>: Update a RADIUS client (NAS).</summary>
public sealed class UpdateClientAppRadius : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/radius");
        group.MapPut("/clients/{clientId:guid}", (Guid appId, Guid clientId, RadiusClientInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateClientCommandAppRadius(appId, clientId, input), ct));
    }
}
