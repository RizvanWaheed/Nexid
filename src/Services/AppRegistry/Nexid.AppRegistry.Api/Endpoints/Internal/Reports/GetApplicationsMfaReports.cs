using Nexid.AppRegistry.Application.Features.Internal.Reports;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Internal.Reports;

/// <summary>GET <c>/internal/reports/applications-mfa</c>: Get applications MFA.</summary>
public sealed class GetApplicationsMfaReports : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/reports/applications-mfa", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetApplicationsMfaQueryReports(), ct));
    }
}
