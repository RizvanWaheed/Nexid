using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Public.BackchannelAuthentication;

/// <summary>Handles <see cref="AuthenticateCommandBackchannelAuthentication"/> (POST <c>/connect/ciba</c>: Backchannel authentication request (OpenID Connect CIBA)).</summary>
public sealed class AuthenticateCommandHandlerBackchannelAuthentication(CibaService ciba) : ICommandHandlerCqrs<AuthenticateCommandBackchannelAuthentication, ProtocolResultContracts>
{
    public async Task<ProtocolResultContracts> HandleAsync(AuthenticateCommandBackchannelAuthentication command, CancellationToken ct)
    {
        return await ciba.AuthenticateAsync(command.Request, command.BasicAuth, ct);
    }
}
