using Microsoft.AspNetCore.Http;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Security;

namespace Nexid.Auth.Tenancy;

/// <summary>Sets the ambient tenant from the signed "tid" claim of the internal context token.</summary>
public sealed class TenantContextMiddlewareTenancy(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext http, ITenantContextTenancy context, ITenantDirectoryTenancy tenants)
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
            if (tenant is not null) context.Set(tenant);
        }
        await next(http);
    }
}
