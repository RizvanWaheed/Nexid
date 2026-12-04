using Nexid.Auth.Federation.Infrastructure.Features.Admin.IdentityProviders;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Federation.Api.Endpoints.Admin.IdentityProviders;

/// <summary>GET <c>/api/admin/identity-providers/callback-uri</c>: Get callback uri.</summary>
public sealed class GetCallbackUriIdentityProviders : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/identity-providers");
        group.MapGet("/callback-uri", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetCallbackUriQueryIdentityProviders(), ct));
    }
}
