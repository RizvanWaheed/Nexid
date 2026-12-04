using Nexid.Auth.Federation.Application.Features.Internal.IdentityProviders;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Federation.Api.Endpoints.Internal.IdentityProviders;

/// <summary>GET <c>/internal/identity-providers/public</c>: List identity providers shown on the login page.</summary>
public sealed class QueryPublicIdentityProviders : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/identity-providers/public", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new QueryPublicQueryIdentityProviders(), ct));
    }
}
