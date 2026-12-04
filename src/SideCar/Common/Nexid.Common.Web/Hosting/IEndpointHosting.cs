using Microsoft.AspNetCore.Routing;

namespace Nexid.Common.Hosting;

/// <summary>
/// One HTTP endpoint (one route and one handler) in its own class. Every service keeps endpoints under
/// <c>Endpoints/{Surface}/{Resource}/{Action}.cs</c>, for example <c>Endpoints/Admin/Users/Create.cs</c>. A service
/// registers all of them with <see cref="EndpointRegistrationExtensionsHosting.MapEndpoints"/>.
/// </summary>
public interface IEndpointHosting
{
    /// <summary>Maps the route. Create the route group with the matching helper
    /// (<c>MapAdminGroup</c>, <c>MapUserGroup</c>, <c>MapEdgeGroup</c> or <c>MapInternalGroup</c>) so the surface's
    /// authorization, antiforgery and rate-limit conventions apply.</summary>
    void MapEndpoint(IEndpointRouteBuilder app);
}
