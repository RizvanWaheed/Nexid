using System.Text;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Privacy.Application.Features.Admin.PrivacyRequests;
using Nexid.Auth.SharedKernel;
using Nexid.Common.Hosting;

namespace Nexid.Privacy.Api.Endpoints.Admin.PrivacyRequests;

/// <summary>GET <c>/api/admin/privacy/requests</c>: List privacy requests.</summary>
public sealed class QueryPrivacyRequests : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/privacy/requests");
        group.MapGet("/", (DsarStatusDomain? status, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryPrivacyRequests(status), ct));
    }
}
