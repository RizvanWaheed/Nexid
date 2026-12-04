using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Authz.Security;

namespace Nexid.Authz.Hosting;

/// <summary>Route groups of the authorization services; endpoints themselves are mapped by the common <c>MapEndpoints</c>.</summary>
public static class EndpointGroupExtensionsHosting
{
    /// <summary>
    /// Management API (models, roles, groups, policies, tuples): reads need <c>authz.read</c> (or admin), writes need
    /// <c>authz.admin</c>. Every call is tenant-scoped.
    /// </summary>
    public static RouteGroupBuilder MapManagementGroup(this IEndpointRouteBuilder app, string prefix, string tag) =>
        app.MapGroup(prefix)
            .WithTags(tag)
            .RequireAuthorization(AuthzPoliciesSecurity.Read)
            .AddEndpointFilter<AdminWriteFilterHosting>()
            .AddEndpointFilter<RequireTenantFilterHosting>();

    /// <summary>Decision API for policy enforcement points: <c>authz.check</c> (or admin, or another Authz service).</summary>
    public static RouteGroupBuilder MapCheckGroup(this IEndpointRouteBuilder app, string prefix, string tag) =>
        app.MapGroup(prefix)
            .WithTags(tag)
            .RequireAuthorization(AuthzPoliciesSecurity.Check)
            .AddEndpointFilter<RequireTenantFilterHosting>();

    /// <summary>Service-to-service API; only internal tokens. Hidden from OpenAPI.</summary>
    public static RouteGroupBuilder MapInternalGroup(this IEndpointRouteBuilder app, string prefix) =>
        app.MapGroup(prefix)
            .ExcludeFromDescription()
            .RequireAuthorization(AuthzPoliciesSecurity.Internal)
            .AddEndpointFilter<RequireTenantFilterHosting>();
}

/// <summary>Non-GET calls on a management group additionally need the admin policy.</summary>
public sealed class AdminWriteFilterHosting(IAuthorizationService authorization) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        if (!HttpMethods.IsGet(http.Request.Method) && !HttpMethods.IsHead(http.Request.Method)
            && !(await authorization.AuthorizeAsync(http.User, AuthzPoliciesSecurity.Admin)).Succeeded)
            return ApiResultsHosting.Problem(StatusCodes.Status403Forbidden, "insufficient_scope", $"This operation needs the {AuthzScopesSecurity.Admin} scope.");
        return await next(context);
    }
}

/// <summary>Rejects calls that carry no tenant before any handler runs.</summary>
public sealed class RequireTenantFilterHosting(Tenancy.ITenantContextTenancy tenant) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next) =>
        tenant.TenantId is null
            ? ApiResultsHosting.Problem(StatusCodes.Status400BadRequest, "tenant_required",
                $"No tenant: the access token has no {AuthzClaimsSecurity.TenantId} claim (or the internal call no {AuthzClaimsSecurity.TenantHeader} header).")
            : await next(context);
}
