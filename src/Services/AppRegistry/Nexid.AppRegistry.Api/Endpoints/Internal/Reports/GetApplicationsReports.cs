using Nexid.AppRegistry.Application.Features.Internal.Reports;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Internal.Reports;

/// <summary>GET <c>/internal/reports/applications</c>: Applications report data.</summary>
public sealed class GetApplicationsReports : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/reports/applications", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetApplicationsQueryReports(), ct));
    }
}
