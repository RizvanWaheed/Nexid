using Nexid.Authz.Hosting;
using Nexid.Authz.Security;

namespace Nexid.Authz.Decision.Api;

/// <summary>Route groups of the decision service.</summary>
internal static class DecisionRoutes
{
    /// <summary>OpenID AuthZEN Authorization API 1.0 for policy enforcement points (<c>authz.check</c>).</summary>
    public static RouteGroupBuilder AuthZen(this IEndpointRouteBuilder app) => app.MapCheckGroup("/access/v1", "AuthZEN");

    /// <summary>Bindings, settings and the decision log (<c>authz.read</c>; writes <c>authz.admin</c>).</summary>
    public static RouteGroupBuilder Management(this IEndpointRouteBuilder app) => app.MapManagementGroup("/v1/decision", "Decision");

    /// <summary>The caller's own entitlements: any valid token of the tenant (audience nexid-authz), no scope required.</summary>
    public static RouteGroupBuilder Self(this IEndpointRouteBuilder app) =>
        app.MapGroup("/v1/decision")
            .WithTags("Entitlements")
            .RequireAuthorization()
            .AddEndpointFilter<RequireTenantFilterHosting>();

    /// <summary>Entitlements of any subject of the tenant: enforcement points (<c>authz.check</c>).</summary>
    public static RouteGroupBuilder Entitlements(this IEndpointRouteBuilder app) => app.MapCheckGroup("/v1/decision", "Entitlements");

    /// <summary>Service-to-service: the engines (profile) and Nexid's token endpoint (token entitlements).</summary>
    public static RouteGroupBuilder Internal(this IEndpointRouteBuilder app) => app.MapInternalGroup("/internal/v1");

    /// <summary>Explain reveals policy internals: <c>authz.read</c>, even though it is a POST.</summary>
    public static RouteGroupBuilder Explain(this IEndpointRouteBuilder app) =>
        app.MapGroup("/v1/decision")
            .WithTags("Decision")
            .RequireAuthorization(AuthzPoliciesSecurity.Read)
            .AddEndpointFilter<RequireTenantFilterHosting>();
}
