using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Contracts;
using Nexid.Governance.Application.Features.Admin.Reviews;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Admin.Reviews;

/// <summary>POST <c>/api/admin/reviews/items/{itemId:guid}</c>: Decide a review item.</summary>
public sealed class DecideItemReviews : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/reviews");
        group.MapPost("/items/{itemId:guid}", (Guid itemId, ItemDecisionInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DecideItemCommandReviews(itemId, input), ct).ToHttpResultAsync());
    }
}
