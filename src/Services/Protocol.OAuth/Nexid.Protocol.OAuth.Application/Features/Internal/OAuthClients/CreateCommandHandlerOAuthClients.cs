using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Internal.OAuthClients;

/// <summary>Handles <see cref="CreateCommandOAuthClients"/> (POST <c>/internal/oauth/clients</c>: Create an OAuth client).</summary>
public sealed class CreateCommandHandlerOAuthClients(OAuthClientService clients) : ICommandHandlerCqrs<CreateCommandOAuthClients, OAuthClientRegisteredContracts>
{
    public Task<OAuthClientRegisteredContracts> HandleAsync(CreateCommandOAuthClients command, CancellationToken ct)
    {
        var r = command.R;
        return clients.RegisterAsync(r.ApplicationId, r.TenantSlug, r.DisplayName,
                new CreateOAuthClientInputContracts(r.Kind, [.. r.RedirectUris], [.. r.PostLogoutRedirectUris], r.AllowRefreshTokens, false), r.ClientId, ct);
    }
}
