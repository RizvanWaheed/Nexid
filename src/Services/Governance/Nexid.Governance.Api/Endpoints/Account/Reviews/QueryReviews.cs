using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Features.Account.Reviews;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Account.Reviews;

/// <summary>GET <c>/api/account/reviews</c>: List review items assigned to me.</summary>
public sealed class QueryReviews : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account");
        group.MapGet("/reviews", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryReviews(), ct));
    }
}
