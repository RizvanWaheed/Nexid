using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Features.Public.ScimGroups;
using Nexid.Protocol.Scim.Application.Services;
using Nexid.Protocol.Scim.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.Hosting;
using static Nexid.Protocol.Scim.Api.Endpoints.ScimEndpointSupportPublic;

namespace Nexid.Protocol.Scim.Api.Endpoints.Public.ScimGroups;

/// <summary>GET <c>/scim/v2/{tenant}/Groups/{id}</c>: Get group.</summary>
public sealed class GetByIdScimGroups : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/scim/v2/{tenant}").AddEndpointFilter(Authenticate).DisableAntiforgery();
        group.MapGet("/Groups/{id}", async (string id, string? excludedAttributes, HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            ScimResult(ScimGroupMapperServices.ToResource(await dispatcher.QueryAsync(new GetByIdQueryScimGroups(Id(id, "Group")), ct), Caller(http).BaseUrl, !Excludes(excludedAttributes, "members"))));
    }
}
