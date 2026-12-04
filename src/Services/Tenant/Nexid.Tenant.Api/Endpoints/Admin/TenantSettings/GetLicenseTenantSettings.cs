using System.Text.RegularExpressions;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Tenant.Application.Features.Admin.TenantSettings;
using Nexid.Common.Hosting;

namespace Nexid.Tenant.Api.Endpoints.Admin.TenantSettings;

/// <summary>GET <c>/api/admin/tenant/license</c>: Get plan and license.</summary>
public sealed class GetLicenseTenantSettings : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/tenant");
        group.MapGet("/license", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetLicenseQueryTenantSettings(), ct));
    }
}
