using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Api.Endpoints;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Public.ClientRegistration;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Public.ClientRegistration;

/// <summary>POST <c>/connect/register</c>: Register a client (RFC 7591).</summary>
public sealed class RegisterClientRegistration : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/connect/register");
        group.MapPost("/", async (HttpContext http, ClientRegistrationRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            RegistrationResponseSupportPublic.Respond(http, await dispatcher.SendAsync(new RegisterCommandClientRegistration(request, RegistrationResponseSupportPublic.Bearer(http), RegistrationResponseSupportPublic.ClientIp(http)), ct)));
    }
}
