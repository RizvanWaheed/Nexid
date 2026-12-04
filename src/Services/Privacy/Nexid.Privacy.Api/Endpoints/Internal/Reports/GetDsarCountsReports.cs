using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Privacy.Application.Features.Internal.Reports;
using Nexid.Common.Hosting;

namespace Nexid.Privacy.Api.Endpoints.Internal.Reports;

/// <summary>GET <c>/internal/reports/dsar-counts</c>: List DSAR counts.</summary>
public sealed class GetDsarCountsReports : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/reports");
        group.MapGet("/dsar-counts", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetDsarCountsQueryReports(), ct));
    }
}
