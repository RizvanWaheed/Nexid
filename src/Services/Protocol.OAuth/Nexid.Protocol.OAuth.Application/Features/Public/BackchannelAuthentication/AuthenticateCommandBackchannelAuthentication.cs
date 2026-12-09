using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Public.BackchannelAuthentication;

/// <summary>POST <c>/connect/ciba</c>: Backchannel authentication request (OpenID Connect CIBA).</summary>
public sealed record AuthenticateCommandBackchannelAuthentication(CibaAuthenticationRequestContracts Request, bool BasicAuth) : ICommandCqrs<ProtocolResultContracts>;
