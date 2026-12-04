using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Features.Admin.Reviews;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Admin.Reviews;

/// <summary>GET <c>/api/admin/reviews/{id:guid}</c>: Get access review campaign.</summary>
public sealed class GetByIdReviews : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/reviews");
        group.MapGet("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetByIdQueryReviews(id), ct));
    }
}
