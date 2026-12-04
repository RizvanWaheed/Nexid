using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Features.Admin.AccessRequests;
using Nexid.Auth.SharedKernel;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Admin.AccessRequests;

/// <summary>GET <c>/api/admin/access-requests</c>: List access requests.</summary>
public sealed class QueryAccessRequests : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/access-requests");
        group.MapGet("/", (AccessRequestStatusDomain? status, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryAccessRequests(status), ct));
    }
}
