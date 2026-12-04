using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Features.Public.ScimUsers;
using Nexid.Protocol.Scim.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.Hosting;
using static Nexid.Protocol.Scim.Api.Endpoints.ScimEndpointSupportPublic;

namespace Nexid.Protocol.Scim.Api.Endpoints.Public.ScimUsers;

/// <summary>PATCH <c>/scim/v2/{tenant}/Users/{id}</c>: Patch user.</summary>
public sealed class PatchScimUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/scim/v2/{tenant}").AddEndpointFilter(Authenticate).DisableAntiforgery();
        group.MapPatch("/Users/{id}", async (string id, HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            UserResult(http, await dispatcher.SendAsync(new PatchCommandScimUsers(Caller(http), Id(id, "User"), await BodyAsync(http, ct)), ct)));
    }
}
