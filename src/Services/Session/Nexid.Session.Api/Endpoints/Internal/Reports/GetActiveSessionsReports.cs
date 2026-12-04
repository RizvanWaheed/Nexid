using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Session.Application.Features.Internal.Reports;
using Nexid.Common.Hosting;

namespace Nexid.Session.Api.Endpoints.Internal.Reports;

/// <summary>GET <c>/internal/reports/active-sessions</c>: List active sessions.</summary>
public sealed class GetActiveSessionsReports : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/reports/active-sessions", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetActiveSessionsQueryReports(), ct));
    }
}
