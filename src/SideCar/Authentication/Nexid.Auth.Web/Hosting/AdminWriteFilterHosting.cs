using Microsoft.AspNetCore.Http;
using Nexid.Auth.Security;

namespace Nexid.Auth.Hosting;

/// <summary>Auditors have read-only access to admin APIs; any mutation requires the tenant-admin role.</summary>
public sealed class AdminWriteFilterHosting : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var user = http.RequestServices.GetService(typeof(CurrentUserSecurity)) as CurrentUserSecurity;
        if (!HttpMethods.IsGet(http.Request.Method) && user?.IsTenantAdmin != true)
            return ValueTask.FromResult<object?>(ApiResultsHosting.Problem(StatusCodes.Status403Forbidden, "forbidden", "Tenant administrator role required."));
        return next(context);
    }
}
