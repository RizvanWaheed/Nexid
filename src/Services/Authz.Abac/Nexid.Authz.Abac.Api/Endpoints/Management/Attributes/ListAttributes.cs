using Nexid.Authz.Abac.Application.Contracts;
using Nexid.Authz.Abac.Application.Features.Attributes;
using Nexid.Authz.Abac.Application.Features.Check;
using Nexid.Authz.Abac.Application.Features.Policies;
using Nexid.Authz.Abac.Application.Features.Settings;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Abac.Api.Endpoints.Management.Attributes;

/// <summary>GET <c>/v1/abac/attributes</c>: List stored attribute records by key prefix</summary>
public sealed class ListAttributes : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/attributes", (string? prefix, string? cursor, int? limit, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ListAttributesQueryAttributes(prefix, cursor, limit ?? 100), ct))
            .WithName("abac.attributes.list")
            .WithSummary("List stored attribute records by key prefix");
}
