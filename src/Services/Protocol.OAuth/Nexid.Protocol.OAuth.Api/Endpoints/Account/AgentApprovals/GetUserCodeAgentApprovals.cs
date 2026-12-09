using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Account.AgentApprovals;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Account.AgentApprovals;

/// <summary>GET <c>/api/account/agent-approvals/user-code</c>: Whether the user has set a CIBA user code.</summary>
public sealed class GetUserCodeAgentApprovals : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/agent-approvals");
        group.MapGet("/user-code", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetUserCodeQueryAgentApprovals(), ct));
    }
}
