using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.OAuth.Application.Features.Internal.OAuthClients;
using OpenIddict.Abstractions;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Internal.OAuthClients;

/// <summary>POST <c>/internal/oauth/clients</c>: Create an OAuth client.</summary>
/// <remarks>App Registry provisioning (Reference App during onboarding).</remarks>
public sealed class CreateOAuthClients : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapPost("/oauth/clients", (RegisterOAuthClientRequestContracts r, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandOAuthClients(r), ct));
    }
}
