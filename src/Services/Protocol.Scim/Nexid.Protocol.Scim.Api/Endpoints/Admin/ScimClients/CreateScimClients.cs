using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Features.Admin.ScimClients;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Scim.Api.Endpoints.Admin.ScimClients;

/// <summary>POST <c>/api/admin/scim/clients</c>: Create SCIM client and token.</summary>
public sealed class CreateScimClients : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/scim/clients");
        group.MapPost("/", (ScimClientInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandScimClients(input), ct).ToHttpResultAsync());
    }
}
