using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Account.AgentApprovals;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Account.AgentApprovals;

/// <summary>GET <c>/api/account/agent-approvals</c>: Approval requests waiting for the signed-in user.</summary>
public sealed class ListAgentApprovals : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/agent-approvals");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryAgentApprovals(), ct));
    }
}
