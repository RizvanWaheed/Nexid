using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Rbac.Application.Features.Entitlements;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Rbac.Api.Endpoints.Internal;

/// <summary>POST <c>/internal/v1/entitlements</c>: Roles and permissions of a subject for tokens and caches</summary>
public sealed class EntitlementsInternal : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Internal()
            .MapPost("/entitlements", (EntitlementsRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) =>
                dispatcher.QueryAsync(new EntitlementsQueryEntitlements(request), ct))
            .WithName("rbac.internal.entitlements")
            .WithSummary("Roles and permissions of a subject for tokens and caches");
}
