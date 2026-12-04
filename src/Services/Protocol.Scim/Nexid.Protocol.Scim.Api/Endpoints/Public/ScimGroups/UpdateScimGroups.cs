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

/// <summary>PUT <c>/scim/v2/{tenant}/Groups/{id}</c>: Replace group.</summary>
public sealed class UpdateScimGroups : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/scim/v2/{tenant}").AddEndpointFilter(Authenticate).DisableAntiforgery();
        group.MapPut("/Groups/{id}", async (string id, HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            ScimResult(ScimGroupMapperServices.ToResource(await dispatcher.SendAsync(new UpdateCommandScimGroups(Caller(http), Id(id, "Group"), await BodyAsync(http, ct)), ct), Caller(http).BaseUrl, true)));
    }
}
