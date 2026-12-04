using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.Entitlements;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.Entitlements;

/// <summary>GET <c>/internal/entitlements/review-source</c>: Get review source.</summary>
public sealed class GetReviewSourceEntitlements : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/entitlements/review-source", (Guid? applicationId, Guid? groupId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetReviewSourceQueryEntitlements(applicationId, groupId), ct));
    }
}
