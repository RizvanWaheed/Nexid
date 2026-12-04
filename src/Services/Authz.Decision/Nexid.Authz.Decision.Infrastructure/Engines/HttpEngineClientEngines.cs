using System.Net.Http.Json;
using Nexid.Authz.Contracts;
using Nexid.Authz.Decision.Application.Abstractions;

namespace Nexid.Authz.Decision.Infrastructure.Engines;

/// <summary>
/// One named HttpClient per engine (<c>engine:{name}</c>), each with the internal token, tenant header and the
/// standard resilience pipeline. Any non-2xx answer or transport error surfaces as an exception, which the decision
/// point turns into Indeterminate for that engine.
/// </summary>
public sealed class HttpEngineClientEngines(IHttpClientFactory clients) : IEngineClientAbstractions
{
    public static string ClientName(string engine) => "engine:" + engine;

    public async Task<EngineEntitlementsContracts> EntitlementsAsync(string engine, EntitlementsRequestContracts request, CancellationToken ct)
    {
        var http = clients.CreateClient(ClientName(engine));
        using var response = await http.PostAsJsonAsync("internal/v1/entitlements", request, AuthzJsonContracts.Options, ct);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"{engine} answered {(int)response.StatusCode} for entitlements.", null, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<EngineEntitlementsContracts>(AuthzJsonContracts.Options, ct)
               ?? throw new HttpRequestException($"{engine} returned empty entitlements.");
    }

    public async Task<EngineDecisionContracts> CheckAsync(string engine, EngineCheckRequestContracts request, CancellationToken ct)
    {
        var http = clients.CreateClient(ClientName(engine));
        using var response = await http.PostAsJsonAsync("internal/v1/check", request, AuthzJsonContracts.Options, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"{engine} answered {(int)response.StatusCode}: {(body.Length > 300 ? body[..300] : body)}", null, response.StatusCode);
        }
        return await response.Content.ReadFromJsonAsync<EngineDecisionContracts>(AuthzJsonContracts.Options, ct)
               ?? throw new HttpRequestException($"{engine} returned an empty decision.");
    }
}
