using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.AppOAuth;

/// <summary>Handles <see cref="RegenerateSecretCommandAppOAuth"/> (POST <c>/api/admin/apps/{appId:guid}/oauth/secret</c>: Regenerate the client secret).</summary>
public sealed class RegenerateSecretCommandHandlerAppOAuth(OAuthClientService clients) : ICommandHandlerCqrs<RegenerateSecretCommandAppOAuth, SecretResponseContracts>
{
    public async Task<SecretResponseContracts> HandleAsync(RegenerateSecretCommandAppOAuth command, CancellationToken ct)
    {
        var appId = command.AppId;
        return new SecretResponseContracts(await clients.RotateSecretAsync(appId, ct));
    }
}
