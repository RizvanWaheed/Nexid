using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.Entitlements;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.Entitlements;

/// <summary>POST <c>/internal/entitlements/grant</c>: Grant an entitlement.</summary>
public sealed class GrantEntitlements : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapPost("/entitlements/grant", (GrantEntitlementRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new GrantCommandEntitlements(request), ct).ToHttpResultAsync());
    }
}
