using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Api.Endpoints;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Public.ClientRegistration;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Public.ClientRegistration;

/// <summary>DELETE <c>/connect/register/{clientId}</c>: Delete a registered client (RFC 7592).</summary>
public sealed class DeleteClientRegistration : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/connect/register");
        group.MapDelete("/{clientId}", async (HttpContext http, string clientId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            RegistrationResponseSupportPublic.Respond(http, await dispatcher.SendAsync(new DeleteCommandClientRegistration(clientId, RegistrationResponseSupportPublic.Bearer(http)), ct)));
    }
}
