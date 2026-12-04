using Nexid.Authz;
using Nexid.Authz.Hosting;

namespace Nexid.Authz.Rebac.Api;

/// <summary>Route groups of the ReBAC API.</summary>
internal static class RebacRoutes
{
    public static RouteGroupBuilder Management(this IEndpointRouteBuilder app) => app.MapManagementGroup("/v1/rebac", "ReBAC").RequireModel(ServiceNames.Rebac);
    public static RouteGroupBuilder Check(this IEndpointRouteBuilder app) => app.MapCheckGroup("/v1/rebac", "ReBAC").RequireModel(ServiceNames.Rebac);
    public static RouteGroupBuilder Internal(this IEndpointRouteBuilder app) => app.MapInternalGroup("/internal/v1");
}
