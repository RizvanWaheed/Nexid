using Nexid.Authz;
using Nexid.Authz.Hosting;

namespace Nexid.Authz.Rbac.Api;

/// <summary>Route groups of the RBAC API.</summary>
internal static class RbacRoutes
{
    public static RouteGroupBuilder Management(this IEndpointRouteBuilder app) => app.MapManagementGroup("/v1/rbac", "RBAC").RequireModel(ServiceNames.Rbac);
    public static RouteGroupBuilder Check(this IEndpointRouteBuilder app) => app.MapCheckGroup("/v1/rbac", "RBAC").RequireModel(ServiceNames.Rbac);
    public static RouteGroupBuilder Internal(this IEndpointRouteBuilder app) => app.MapInternalGroup("/internal/v1");
}
