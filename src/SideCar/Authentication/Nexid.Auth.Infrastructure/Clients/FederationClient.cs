using Nexid.Auth.Contracts;
using Nexid.Auth.Http;

namespace Nexid.Auth.Clients;

public sealed class FederationClient(HttpClient http) : ServiceClientBaseHttp(http, ServiceNames.Federation), IFederationClientClientContracts
{
    public async Task<IReadOnlyList<PublicProviderDtoContracts>> GetPublicProvidersAsync(CancellationToken ct = default) =>
        await GetAsync<List<PublicProviderDtoContracts>>("internal/identity-providers/public", ct) ?? [];
}
