using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Api.Endpoints;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Public.BackchannelAuthentication;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Public.BackchannelAuthentication;

/// <summary>POST <c>/connect/ciba</c>: Backchannel authentication request (OpenID Connect CIBA).</summary>
public sealed class AuthenticateBackchannelAuthentication : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/connect/ciba");
        group.MapPost("/", async (HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
        {
            var (request, basic) = await BackchannelRequestSupportPublic.ReadAsync(http, ct);
            return BackchannelRequestSupportPublic.Respond(http, await dispatcher.SendAsync(new AuthenticateCommandBackchannelAuthentication(request, basic), ct));
        });
    }
}
