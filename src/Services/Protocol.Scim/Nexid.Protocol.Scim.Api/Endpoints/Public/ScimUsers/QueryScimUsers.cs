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

/// <summary>GET <c>/scim/v2/{tenant}/Users</c>: List or filter users.</summary>
public sealed class QueryScimUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/scim/v2/{tenant}").AddEndpointFilter(Authenticate).DisableAntiforgery();
        group.MapGet("/Users", async (string? filter, int? startIndex, int? count, HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            ScimResult(await dispatcher.QueryAsync(new ListQueryScimUsers(Caller(http), filter, startIndex, count), ct)));
    }
}
