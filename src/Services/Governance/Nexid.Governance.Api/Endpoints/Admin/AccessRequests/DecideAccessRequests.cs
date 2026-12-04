using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Contracts;
using Nexid.Governance.Application.Features.Admin.AccessRequests;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Admin.AccessRequests;

/// <summary>POST <c>/api/admin/access-requests/{id:guid}/decision</c>: Approve or reject an access request.</summary>
public sealed class DecideAccessRequests : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/access-requests");
        group.MapPost("/{id:guid}/decision", (Guid id, DecisionInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DecideCommandAccessRequests(id, input), ct).ToHttpResultAsync());
    }
}
