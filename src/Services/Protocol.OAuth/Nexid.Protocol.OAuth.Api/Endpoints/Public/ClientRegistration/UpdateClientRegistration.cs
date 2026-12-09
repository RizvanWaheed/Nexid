using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Api.Endpoints;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Public.ClientRegistration;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Public.ClientRegistration;

/// <summary>PUT <c>/connect/register/{clientId}</c>: Update a registered client (RFC 7592).</summary>
public sealed class UpdateClientRegistration : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/connect/register");
        group.MapPut("/{clientId}", async (HttpContext http, string clientId, ClientRegistrationRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            RegistrationResponseSupportPublic.Respond(http, await dispatcher.SendAsync(new UpdateCommandClientRegistration(clientId, RegistrationResponseSupportPublic.Bearer(http), request), ct)));
    }
}
