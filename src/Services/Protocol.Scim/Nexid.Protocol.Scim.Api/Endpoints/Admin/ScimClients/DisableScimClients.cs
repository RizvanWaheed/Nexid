using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Scim.Application.Features.Admin.ScimClients;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Scim.Api.Endpoints.Admin.ScimClients;

/// <summary>POST <c>/api/admin/scim/clients/{id:guid}/disable</c>: Disable SCIM client.</summary>
public sealed class DisableScimClients : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/scim/clients");
        group.MapPost("/{id:guid}/disable", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DisableCommandScimClients(id), ct).ToHttpResultAsync());
    }
}
