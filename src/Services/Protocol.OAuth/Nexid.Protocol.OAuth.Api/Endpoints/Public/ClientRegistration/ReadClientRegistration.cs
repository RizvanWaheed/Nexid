using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Api.Endpoints;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Public.ClientRegistration;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Public.ClientRegistration;

/// <summary>GET <c>/connect/register/{clientId}</c>: Read a registered client (RFC 7592).</summary>
public sealed class ReadClientRegistration : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/connect/register");
        group.MapGet("/{clientId}", async (HttpContext http, string clientId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            RegistrationResponseSupportPublic.Respond(http, await dispatcher.QueryAsync(new ReadQueryClientRegistration(clientId, RegistrationResponseSupportPublic.Bearer(http)), ct)));
    }
}
