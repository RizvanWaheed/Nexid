using Nexid.Auth.Federation.Application.Features.Admin.IdentityProviders;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Federation.Api.Endpoints.Admin.IdentityProviders;

/// <summary>GET <c>/api/admin/identity-providers</c>: List identity providers.</summary>
public sealed class QueryIdentityProviders : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/identity-providers");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryIdentityProviders(), ct));
    }
}
