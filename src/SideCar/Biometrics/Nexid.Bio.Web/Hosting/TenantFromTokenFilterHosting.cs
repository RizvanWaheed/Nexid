using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;

namespace Nexid.Bio.Hosting;

/// <summary>
/// API endpoints authenticate after the tenant middleware has run (their scheme is not the default), so this filter
/// sets the request tenant from the token's tenant claim, and refuses suspended organisations.
/// </summary>
public sealed class TenantFromTokenFilterHosting : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var tenants = http.RequestServices.GetRequiredService<ITenantContextTenancy>();
        if (tenants.Tenant is null && Guid.TryParse(http.User.FindFirst(NexidClaimsSecurity.TenantId)?.Value, out var tenantId))
        {
            var tenant = await http.RequestServices.GetRequiredService<ITenantDirectoryTenancy>().GetByIdAsync(tenantId, http.RequestAborted);
            if (tenant is null) return Results.Problem(title: "Unknown organisation.", statusCode: StatusCodes.Status403Forbidden, extensions: new Dictionary<string, object?> { ["code"] = "tenant_unknown" });
            if (tenant.Status == TenantStatusDomain.Suspended)
                return Results.Problem(title: "This organisation is suspended.", statusCode: StatusCodes.Status403Forbidden, extensions: new Dictionary<string, object?> { ["code"] = "tenant_suspended" });
            tenants.Set(tenant);
        }
        return tenants.Tenant is null
            ? Results.Problem(title: "The request has no organisation.", statusCode: StatusCodes.Status403Forbidden, extensions: new Dictionary<string, object?> { ["code"] = "tenant_required" })
            : await next(context);
    }
}
