using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Contracts;
using Nexid.Governance.Application.Features.Account.Reviews;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Account.Reviews;

/// <summary>POST <c>/api/account/reviews/items/{id:guid}</c>: Decide a review item.</summary>
public sealed class DecideItemReviews : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account");
        group.MapPost("/reviews/items/{id:guid}", (Guid id, ItemDecisionInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DecideItemCommandReviews(id, input), ct).ToHttpResultAsync());
    }
}
