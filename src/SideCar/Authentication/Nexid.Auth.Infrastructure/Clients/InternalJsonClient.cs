using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Http;
using Nexid.Auth.Messaging;
using Nexid.Auth.Security;

namespace Nexid.Auth.Clients;

/// <summary>Generic signed GET against any service, used for fan-out queries (privacy exports, reports).</summary>
public sealed class InternalJsonClient(IHttpClientFactory factory) : IInternalJsonClientClientContracts
{
    public static string ClientName(string service) => "internal-json:" + service;

    public async Task<JsonElement?> GetAsync(string service, string path, CancellationToken ct = default)
    {
        var http = factory.CreateClient(ClientName(service));
        using var response = await http.GetAsync(path, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>(EventTypeRegistryMessaging.Json, ct);
    }

    public async Task<JsonElement?> PostAsync(string service, string path, object body, CancellationToken ct = default)
    {
        var http = factory.CreateClient(ClientName(service));
        // Serialised as its runtime type (anonymous objects and records alike), with the bus's JSON conventions.
        using var content = JsonContent.Create(body, body.GetType(), options: EventTypeRegistryMessaging.Json);
        using var response = await http.PostAsync(path, content, ct);
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.NoContent) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>(EventTypeRegistryMessaging.Json, ct);
    }
}
