using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Features.Account.Approvals;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Account.Approvals;

/// <summary>GET <c>/api/account/approvals</c>: List approvals waiting for me.</summary>
public sealed class QueryApprovals : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account");
        group.MapGet("/approvals", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryApprovals(), ct));
    }
}
