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

/// <summary>POST <c>/scim/v2/{tenant}/Users</c>: Create user.</summary>
public sealed class CreateScimUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/scim/v2/{tenant}").AddEndpointFilter(Authenticate).DisableAntiforgery();
        group.MapPost("/Users", async (HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            UserResult(http, await dispatcher.SendAsync(new CreateCommandScimUsers(Caller(http), await BodyAsync(http, ct)), ct), StatusCodes.Status201Created));
    }
}
