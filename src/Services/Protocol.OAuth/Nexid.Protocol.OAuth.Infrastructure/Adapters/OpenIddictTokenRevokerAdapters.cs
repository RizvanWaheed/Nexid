using Microsoft.Extensions.Logging;
using Nexid.Protocol.OAuth.Application.Abstractions;
using OpenIddict.Abstractions;

namespace Nexid.Protocol.OAuth.Infrastructure.Adapters;

public sealed class OpenIddictTokenRevokerAdapters(IOpenIddictAuthorizationManager authorizations, IOpenIddictTokenManager tokens, ILogger<OpenIddictTokenRevokerAdapters> logger)
    : ITokenRevokerAbstractions
{
    public async Task<int> RevokeSubjectAsync(Guid userId, CancellationToken ct)
    {
        var subject = userId.ToString();
        var revoked = 0;
        await foreach (var authorization in authorizations.FindBySubjectAsync(subject, ct))
            if (await authorizations.TryRevokeAsync(authorization, ct)) revoked++;
        await foreach (var token in tokens.FindBySubjectAsync(subject, ct))
            if (await tokens.TryRevokeAsync(token, ct)) revoked++;
        if (revoked > 0) logger.LogInformation("Revoked {Count} OAuth grants for {UserId}", revoked, userId);
        return revoked;
    }
}
