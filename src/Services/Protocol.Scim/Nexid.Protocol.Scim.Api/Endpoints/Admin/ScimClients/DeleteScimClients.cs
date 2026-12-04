using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Scim.Application.Features.Admin.ScimClients;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Scim.Api.Endpoints.Admin.ScimClients;

/// <summary>DELETE <c>/api/admin/scim/clients/{id:guid}</c>: Delete SCIM client.</summary>
public sealed class DeleteScimClients : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/scim/clients");
        group.MapDelete("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteCommandScimClients(id), ct).ToHttpResultAsync());
    }
}
