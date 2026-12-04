using Nexid.AppRegistry.Application.Features.Admin.Apps;
using Nexid.AppRegistry.Domain;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Admin.Apps;

/// <summary>PUT <c>/api/admin/apps/{id:guid}/claims</c>: Update claims of app.</summary>
public sealed class UpdateClaimsApps : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps");
        group.MapPut("/{id:guid}/claims", (Guid id, List<ClaimMapping> mappings, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateClaimsCommandApps(id, mappings), ct).ToHttpResultAsync());
    }
}
