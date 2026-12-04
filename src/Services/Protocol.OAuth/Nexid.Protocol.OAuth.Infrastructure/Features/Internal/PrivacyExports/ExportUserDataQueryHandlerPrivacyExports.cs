using Nexid.Common.Cqrs;
using OpenIddict.Abstractions;

namespace Nexid.Protocol.OAuth.Infrastructure.Features.Internal.PrivacyExports;

/// <summary>Handles <see cref="ExportUserDataQueryPrivacyExports"/> (GET <c>/internal/privacy/export/{userId:guid}</c>: Export a user's data from this service).</summary>
public sealed class ExportUserDataQueryHandlerPrivacyExports(IOpenIddictAuthorizationManager authorizations, IOpenIddictApplicationManager applications) : IQueryHandlerCqrs<ExportUserDataQueryPrivacyExports, object>
{
    public async Task<object> HandleAsync(ExportUserDataQueryPrivacyExports query, CancellationToken ct)
    {
        var userId = query.UserId;
        var grants = new List<object>();
        await foreach (var authorization in authorizations.FindBySubjectAsync(userId.ToString(), ct))
        {
            var appId = await authorizations.GetApplicationIdAsync(authorization, ct);
            var client = appId is null ? null : await applications.FindByIdAsync(appId, ct);
            grants.Add(new
            {
                application = client is null ? null : await applications.GetDisplayNameAsync(client, ct),
                scopes = await authorizations.GetScopesAsync(authorization, ct),
                status = await authorizations.GetStatusAsync(authorization, ct),
                createdAt = await authorizations.GetCreationDateAsync(authorization, ct),
            });
        }
        return new { oauthAuthorizations = grants };
    }
}
