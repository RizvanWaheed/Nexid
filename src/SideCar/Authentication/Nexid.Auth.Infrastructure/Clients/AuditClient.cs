using Nexid.Auth.Contracts;
using Nexid.Auth.Http;

namespace Nexid.Auth.Clients;

public sealed class AuditClient(HttpClient http) : ServiceClientBaseHttp(http, ServiceNames.Audit), IAuditClientClientContracts
{
    public async Task<AuditCountsDtoContracts> GetCountsAsync(CancellationToken ct = default) =>
        await GetAsync<AuditCountsDtoContracts>("internal/reports/audit-counts", ct) ?? new AuditCountsDtoContracts(0, 0);
}
