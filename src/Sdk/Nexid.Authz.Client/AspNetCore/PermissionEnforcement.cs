using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Nexid.Authz.Client.AspNetCore;

/// <summary>
/// Coarse-grained check on the caller's entitlements (<c>"document:read"</c>, optionally at the scope in route value
/// <see cref="ScopeRouteValue"/>) — no decision call when the tenant delivers entitlements in the token.
/// </summary>
public sealed record PermissionRequirementAspNetCore(string Permission, string? ScopeRouteValue = null) : IAuthorizationRequirement;

public sealed class PermissionRequirementHandlerAspNetCore(IEntitlementsProvider entitlements) : AuthorizationHandler<PermissionRequirementAspNetCore>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirementAspNetCore requirement)
    {
        var http = context.Resource as HttpContext;
        var e = await entitlements.GetAsync(context.User, http?.RequestAborted ?? CancellationToken.None);
        if (PermissionFilterAspNetCore.Allows(e, requirement, http)) context.Succeed(requirement);
    }
}

/// <summary>Minimal-API filter: 401 without a user, 403 (problem+json) without the permission.</summary>
public sealed class PermissionFilterAspNetCore(PermissionRequirementAspNetCore requirement) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        if (http.User.Identity?.IsAuthenticated != true) return Results.Unauthorized();
        var e = await http.RequestServices.GetRequiredService<IEntitlementsProvider>().GetAsync(http.User, http.RequestAborted);
        return Allows(e, requirement, http)
            ? await next(context)
            : Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Access denied",
                detail: $"The permission {requirement.Permission} is required.",
                extensions: new Dictionary<string, object?> { ["entitlements_source"] = e.Source.ToString().ToLowerInvariant() });
    }

    public static bool Allows(EntitlementsModel e, PermissionRequirementAspNetCore requirement, HttpContext? http)
    {
        var scope = requirement.ScopeRouteValue is { } name && http?.Request.RouteValues[name]?.ToString() is { Length: > 0 } s
            ? (s.StartsWith('/') ? s : "/" + s)
            : null;
        return scope is null ? e.HasPermission(requirement.Permission) : e.HasPermission(requirement.Permission.Split('@')[0] + "@" + scope);
    }
}

public static class PermissionEndpointExtensionsAspNetCore
{
    /// <summary><c>app.MapGet("/reports", …).RequirePermission("report:read")</c>.</summary>
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string permission, string? scopeRouteValue = null)
        where TBuilder : IEndpointConventionBuilder =>
        builder.AddEndpointFilter(new PermissionFilterAspNetCore(new PermissionRequirementAspNetCore(permission, scopeRouteValue)));
}
