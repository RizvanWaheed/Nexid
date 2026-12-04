using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Radius.Application.Contracts;
using Nexid.Protocol.Radius.Application.Features.Admin.AppRadius;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Radius.Api.Endpoints.Admin.AppRadius;

/// <summary>POST <c>/api/admin/apps/{appId:guid}/radius/clients</c>: Add a RADIUS client (NAS).</summary>
public sealed class AddClientAppRadius : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/radius");
        group.MapPost("/clients", (Guid appId, RadiusClientInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new AddClientCommandAppRadius(appId, input), ct).ToHttpResultAsync());
    }
}
