using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Features.Admin.Reviews;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Admin.Reviews;

/// <summary>POST <c>/api/admin/reviews/{id:guid}/close</c>: Close a review campaign.</summary>
public sealed class CloseReviews : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/reviews");
        group.MapPost("/{id:guid}/close", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CloseCommandReviews(id), ct));
    }
}
