using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Features.Admin.Reviews;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Admin.Reviews;

/// <summary>GET <c>/api/admin/reviews</c>: List access review campaigns.</summary>
public sealed class QueryReviews : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/reviews");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryReviews(), ct));
    }
}
