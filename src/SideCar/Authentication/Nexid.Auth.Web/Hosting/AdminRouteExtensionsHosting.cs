using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Security;

namespace Nexid.Auth.Hosting;

public static class AdminRouteExtensionsHosting
{
    /// <summary>Admin group: tenant admins (read/write) and auditors (read-only).</summary>
    public static RouteGroupBuilder MapAdminGroup(this IEndpointRouteBuilder app, string prefix) =>
        app.MapGroup(prefix).RequireAuthorization(PoliciesSecurity.AdminOrAuditor).AddEndpointFilter<AdminWriteFilterHosting>();

    public static RouteGroupBuilder MapUserGroup(this IEndpointRouteBuilder app, string prefix) =>
        app.MapGroup(prefix).RequireAuthorization(PoliciesSecurity.User);

    public static RouteGroupBuilder MapEdgeGroup(this IEndpointRouteBuilder app, string prefix) =>
        app.MapGroup(prefix).RequireAuthorization(PoliciesSecurity.Edge);

    public static RouteGroupBuilder MapInternalGroup(this IEndpointRouteBuilder app, string prefix) =>
        app.MapGroup(prefix).RequireAuthorization(PoliciesSecurity.Service).ExcludeFromDescription();
}
