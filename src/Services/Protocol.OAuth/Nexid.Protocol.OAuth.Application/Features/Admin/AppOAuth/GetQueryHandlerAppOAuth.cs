using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.AppOAuth;

/// <summary>Handles <see cref="GetQueryAppOAuth"/> (GET <c>/api/admin/apps/{appId:guid}/oauth</c>: Get OAuth/OIDC client settings).</summary>
public sealed class GetQueryHandlerAppOAuth(OAuthClientService clients) : IQueryHandlerCqrs<GetQueryAppOAuth, OAuthSettingsViewContracts>
{
    public Task<OAuthSettingsViewContracts> HandleAsync(GetQueryAppOAuth query, CancellationToken ct)
    {
        var appId = query.AppId;
        return clients.GetAsync(appId, ct);
    }
}
