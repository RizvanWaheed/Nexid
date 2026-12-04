using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Groups.Application.Features.Entitlements;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Groups.Api.Endpoints.Internal;

/// <summary>POST <c>/internal/v1/entitlements</c>: Groups and grant permissions of a subject for tokens and caches</summary>
public sealed class EntitlementsInternal : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Internal()
            .MapPost("/entitlements", (EntitlementsRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) =>
                dispatcher.QueryAsync(new EntitlementsQueryEntitlements(request), ct))
            .WithName("groups.internal.entitlements")
            .WithSummary("Groups and grant permissions of a subject for tokens and caches");
}
