using Nexid.Auth.Contracts;
using Nexid.Auth.Http;

namespace Nexid.Auth.Clients;

public sealed class PrivacyClient(HttpClient http) : ServiceClientBaseHttp(http, ServiceNames.Privacy), IPrivacyClientClientContracts
{
    public async Task<DsarCountsDtoContracts> GetCountsAsync(CancellationToken ct = default) =>
        await GetAsync<DsarCountsDtoContracts>("internal/reports/dsar-counts", ct) ?? new DsarCountsDtoContracts(0, 0);
}
