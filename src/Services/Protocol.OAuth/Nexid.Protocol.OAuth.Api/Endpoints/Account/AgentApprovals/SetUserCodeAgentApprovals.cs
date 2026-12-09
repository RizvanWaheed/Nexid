using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Account.AgentApprovals;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Account.AgentApprovals;

/// <summary>PUT <c>/api/account/agent-approvals/user-code</c>: Set the CIBA user code.</summary>
public sealed class SetUserCodeAgentApprovals : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/agent-approvals");
        group.MapPut("/user-code", (CibaUserCodeInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new SetUserCodeCommandAgentApprovals(input), ct).ToHttpResultAsync());
    }
}
