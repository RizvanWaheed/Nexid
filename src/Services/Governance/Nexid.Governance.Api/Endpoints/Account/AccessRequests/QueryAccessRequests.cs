using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Features.Account.AccessRequests;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Account.AccessRequests;

/// <summary>GET <c>/api/account/access-requests</c>: List my access requests.</summary>
public sealed class QueryAccessRequests : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account");
        group.MapGet("/access-requests", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryAccessRequests(), ct));
    }
}
