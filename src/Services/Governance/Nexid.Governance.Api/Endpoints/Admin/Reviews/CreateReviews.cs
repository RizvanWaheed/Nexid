using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Contracts;
using Nexid.Governance.Application.Features.Admin.Reviews;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Admin.Reviews;

/// <summary>POST <c>/api/admin/reviews</c>: Create an access review campaign.</summary>
public sealed class CreateReviews : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/reviews");
        group.MapPost("/", (CampaignInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandReviews(input), ct).ToHttpResultAsync());
    }
}
