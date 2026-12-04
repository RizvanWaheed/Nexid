using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Features.Admin.Reports;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Admin.Reports;

/// <summary>GET <c>/api/admin/reports/privileged</c>: Privileged access report.</summary>
public sealed class GetPrivilegedReports : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/reports");
        group.MapGet("/privileged", (string? format, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetPrivilegedQueryReports(format), ct).ToHttpResultAsync());
    }
}
