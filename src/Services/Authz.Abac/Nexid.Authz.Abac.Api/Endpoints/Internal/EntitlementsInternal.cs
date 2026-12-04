using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Abac.Application.Features.Entitlements;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Abac.Api.Endpoints.Internal;

/// <summary>POST <c>/internal/v1/entitlements</c>: Selected stored attributes of a subject for tokens and caches</summary>
public sealed class EntitlementsInternal : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Internal()
            .MapPost("/entitlements", (EntitlementsRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) =>
                dispatcher.QueryAsync(new EntitlementsQueryEntitlements(request), ct))
            .WithName("abac.internal.entitlements")
            .WithSummary("Selected stored attributes of a subject for tokens and caches");
}
