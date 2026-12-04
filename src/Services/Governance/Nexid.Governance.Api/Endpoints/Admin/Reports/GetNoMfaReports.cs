using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Features.Admin.Reports;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Admin.Reports;

/// <summary>GET <c>/api/admin/reports/no-mfa</c>: Users without MFA report.</summary>
public sealed class GetNoMfaReports : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/reports");
        group.MapGet("/no-mfa", (string? format, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetNoMfaQueryReports(format), ct).ToHttpResultAsync());
    }
}
