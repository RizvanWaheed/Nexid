using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.Entitlements;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.Entitlements;

/// <summary>POST <c>/internal/entitlements/revoke</c>: Revoke an entitlement.</summary>
public sealed class RevokeEntitlements : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapPost("/entitlements/revoke", (RevokeEntitlementRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RevokeCommandEntitlements(request), ct).ToHttpResultAsync());
    }
}
