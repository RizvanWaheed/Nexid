using Nexid.Auth.SharedKernel;
using Nexid.Auth.Security;

namespace Nexid.Gateway.Context;

/// <summary>
/// Edge authentication: drops any client-supplied internal header, turns the session cookie into a signed context token
/// (user or anonymous, with the resolved tenant) and blocks suspended tenants. Only proxied paths are processed.
/// </summary>
public sealed class GatewayContextMiddlewareContext(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext http, SessionResolverContext sessions, TenantResolverContext tenants, ContextTokenFactoryContext factory)
    {
        foreach (var header in http.Request.Headers.Keys.Where(k => k.Equals(NexidHeadersSecurity.Context, StringComparison.OrdinalIgnoreCase)).ToList())
            http.Request.Headers.Remove(header);

        if (!IsProxied(http.Request.Path))
        {
            await next(http);
            return;
        }

        var session = await sessions.ResolveAsync(http);
        var resolution = await tenants.ResolveAsync(http, session);

        if (resolution.Tenant is { Status: TenantStatusDomain.Suspended } && http.Request.Path.StartsWithSegments("/api"))
        {
            http.Response.StatusCode = StatusCodes.Status403Forbidden;
            await http.Response.WriteAsJsonAsync(new { title = "This organisation is suspended.", code = "tenant_suspended", status = 403 });
            return;
        }

        if (TenantResolverContext.IsSessionScoped(http.Request.Path) && session is null)
        {
            http.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await http.Response.WriteAsJsonAsync(new { title = "Sign in first.", code = "unauthenticated", status = 401 });
            return;
        }

        http.Items[GatewayItemsContext.ContextToken] = session is not null && resolution.SessionApplies && resolution.Tenant is { } t
            ? factory.ForUser(session, t.Id)
            : session is not null && resolution.Tenant is null && http.Request.Path.StartsWithSegments("/connect")
                ? factory.ForUser(session, session.TenantId)
                : factory.ForAnonymous(resolution.Tenant?.Id);

        await next(http);
    }

    private static bool IsProxied(PathString path) =>
        path.StartsWithSegments("/api") || path.StartsWithSegments("/connect") || path.StartsWithSegments("/.well-known");
}
