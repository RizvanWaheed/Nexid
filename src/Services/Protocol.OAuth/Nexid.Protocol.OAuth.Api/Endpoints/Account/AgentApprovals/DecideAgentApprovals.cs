using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Account.AgentApprovals;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Account.AgentApprovals;

/// <summary>POST <c>/api/account/agent-approvals/{id}</c>: Approve or deny a request.</summary>
public sealed class DecideAgentApprovals : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/agent-approvals");
        group.MapPost("/{id:guid}", (Guid id, CibaDecisionInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DecideCommandAgentApprovals(id, input), ct).ToHttpResultAsync());
    }
}
