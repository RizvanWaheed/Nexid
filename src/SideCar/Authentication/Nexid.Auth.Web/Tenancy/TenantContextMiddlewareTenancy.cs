using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Security;

namespace Nexid.Auth.Tenancy;

/// <summary>
/// Sets the ambient tenant from the signed "tid" claim of the internal context token. Refuses suspended organisations and,
/// when data residency is configured, organisations that belong to another region (421 Misdirected Request, with the
/// address of the installation that serves them).
/// </summary>
public sealed class TenantContextMiddlewareTenancy(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext http, ITenantContextTenancy context, ITenantDirectoryTenancy tenants, IOptions<NexidOptions> options)
    {
        if (Guid.TryParse(http.User.FindFirst(NexidClaimsSecurity.TenantId)?.Value, out var tenantId))
        {
            var tenant = await tenants.GetByIdAsync(tenantId, http.RequestAborted);
            if (tenant is { Status: TenantStatusDomain.Suspended } && !http.Request.Path.StartsWithSegments("/internal"))
            {
                http.Response.StatusCode = StatusCodes.Status403Forbidden;
                await http.Response.WriteAsJsonAsync(new { title = "This organisation is suspended.", code = "tenant_suspended", status = 403 });
                return;
            }
            var residency = options.Value.Residency;
            if (tenant is not null && ResidencyGuardTenancy.Misplaced(residency, tenant.DataResidency.Region) && !http.Request.Path.StartsWithSegments("/internal"))
            {
                var home = tenant.DataResidency.Region!;
                http.Response.StatusCode = StatusCodes.Status421MisdirectedRequest;
                await http.Response.WriteAsJsonAsync(new
                {
                    title = "This organisation's data is held in another region.", code = "data_residency", status = 421,
                    region = home, location = residency.OriginOf(home),
                });
                return;
            }
            if (tenant is not null) context.Set(tenant);
        }
        await next(http);
    }
}
