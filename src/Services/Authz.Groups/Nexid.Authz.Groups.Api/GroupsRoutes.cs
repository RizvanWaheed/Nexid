using Nexid.Authz;
using Nexid.Authz.Hosting;

namespace Nexid.Authz.Groups.Api;

/// <summary>Route groups of the Groups API.</summary>
internal static class GroupsRoutes
{
    public static RouteGroupBuilder Management(this IEndpointRouteBuilder app) => app.MapManagementGroup("/v1/groups", "Groups").RequireModel(ServiceNames.Groups);
    public static RouteGroupBuilder Check(this IEndpointRouteBuilder app) => app.MapCheckGroup("/v1/groups", "Groups").RequireModel(ServiceNames.Groups);
    public static RouteGroupBuilder Internal(this IEndpointRouteBuilder app) => app.MapInternalGroup("/internal/v1");
}
