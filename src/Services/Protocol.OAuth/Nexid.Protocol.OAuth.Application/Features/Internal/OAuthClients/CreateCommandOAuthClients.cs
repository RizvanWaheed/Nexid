using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Protocol.OAuth.Application.Features.Internal.OAuthClients;

/// <summary>POST <c>/internal/oauth/clients</c>: Create an OAuth client.</summary>
public sealed record CreateCommandOAuthClients(RegisterOAuthClientRequestContracts R) : ICommandCqrs<OAuthClientRegisteredContracts>;
