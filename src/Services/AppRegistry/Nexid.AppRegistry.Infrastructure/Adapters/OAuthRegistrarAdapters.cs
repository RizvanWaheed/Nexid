using Nexid.AppRegistry.Application.Abstractions;
using Nexid.Auth;
using Nexid.Auth.Contracts;
using Nexid.Auth.Http;

namespace Nexid.AppRegistry.Infrastructure.Adapters;

public sealed class OAuthRegistrarAdapters(HttpClient http) : ServiceClientBaseHttp(http, ServiceNames.OAuth), IOAuthRegistrarAbstractions
{
    public async Task<OAuthClientRegisteredContracts> RegisterAsync(RegisterOAuthClientRequestContracts request, CancellationToken ct) =>
        (await PostAsync<OAuthClientRegisteredContracts>("internal/oauth/clients", request, ct))!;
}
