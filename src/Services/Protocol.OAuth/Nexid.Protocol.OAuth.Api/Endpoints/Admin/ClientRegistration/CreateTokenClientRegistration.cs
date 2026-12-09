using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Admin.ClientRegistration;

/// <summary>POST <c>/api/admin/oauth/registration/tokens</c>: Create an initial access token (shown once).</summary>
public sealed class CreateTokenClientRegistration : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/oauth/registration");
        group.MapPost("/tokens", (InitialAccessTokenInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateTokenCommandClientRegistration(input), ct).ToHttpResultAsync());
    }
}
