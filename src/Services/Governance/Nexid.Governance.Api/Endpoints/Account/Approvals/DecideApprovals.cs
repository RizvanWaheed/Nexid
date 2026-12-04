using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Contracts;
using Nexid.Governance.Application.Features.Account.Approvals;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Account.Approvals;

/// <summary>POST <c>/api/account/approvals/{id:guid}</c>: Approve or reject a request.</summary>
public sealed class DecideApprovals : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account");
        group.MapPost("/approvals/{id:guid}", (Guid id, DecisionInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DecideCommandApprovals(id, input), ct).ToHttpResultAsync());
    }
}
