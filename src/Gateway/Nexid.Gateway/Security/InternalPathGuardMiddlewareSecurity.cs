namespace Nexid.Gateway.Security;

/// <summary>Service-to-service endpoints are never reachable from the Internet, whatever the route table says.</summary>
public sealed class InternalPathGuardMiddlewareSecurity(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext http)
    {
        if (http.Request.Path.StartsWithSegments("/internal") || http.Request.Path.StartsWithSegments("/api/internal"))
        {
            http.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        }
        return next(http);
    }
}
