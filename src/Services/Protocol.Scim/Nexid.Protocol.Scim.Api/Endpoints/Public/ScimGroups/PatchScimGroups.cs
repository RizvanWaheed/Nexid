using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Features.Public.ScimGroups;
using Nexid.Protocol.Scim.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.Hosting;
using static Nexid.Protocol.Scim.Api.Endpoints.ScimEndpointSupportPublic;

namespace Nexid.Protocol.Scim.Api.Endpoints.Public.ScimGroups;

/// <summary>PATCH <c>/scim/v2/{tenant}/Groups/{id}</c>: Patch group.</summary>
public sealed class PatchScimGroups : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/scim/v2/{tenant}").AddEndpointFilter(Authenticate).DisableAntiforgery();
        group.MapPatch("/Groups/{id}", async (string id, HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
        {
            await dispatcher.SendAsync(new PatchCommandScimGroups(Caller(http), Id(id, "Group"), await BodyAsync(http, ct)), ct);
            return Results.NoContent(); // RFC 7644 §3.5.2: 204 when the resource is not returned
        });
    }
}
