using Nexid.Authz;
using Nexid.Authz.Hosting;

namespace Nexid.Authz.Abac.Api;

/// <summary>Route groups of the ABAC API.</summary>
internal static class AbacRoutes
{
    public static RouteGroupBuilder Management(this IEndpointRouteBuilder app) => app.MapManagementGroup("/v1/abac", "ABAC").RequireModel(ServiceNames.Abac);
    public static RouteGroupBuilder Check(this IEndpointRouteBuilder app) => app.MapCheckGroup("/v1/abac", "ABAC").RequireModel(ServiceNames.Abac);
    public static RouteGroupBuilder Internal(this IEndpointRouteBuilder app) => app.MapInternalGroup("/internal/v1");
}
