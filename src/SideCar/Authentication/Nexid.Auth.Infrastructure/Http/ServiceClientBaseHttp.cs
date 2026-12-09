using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Messaging;

namespace Nexid.Auth.Http;

/// <summary>Typed client base: JSON in/out, downstream problem responses re-thrown as <see cref="RemoteServiceExceptionDomain"/>.</summary>
public abstract class ServiceClientBaseHttp(HttpClient http, string service)
{
    protected HttpClient Http { get; } = http;
    protected static JsonSerializerOptions Json => EventTypeRegistryMessaging.Json;

    protected async Task<T?> GetAsync<T>(string path, CancellationToken ct, bool nullOnNotFound = true)
    {
        using var response = await Http.GetAsync(path, ct);
        if (nullOnNotFound && response.StatusCode == HttpStatusCode.NotFound) return default;
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<T>(Json, ct);
    }

    protected async Task<TResponse?> PostAsync<TResponse>(string path, object? body, CancellationToken ct, Guid? tenant = null)
    {
        using var response = await SendAsync(HttpMethod.Post, path, body, tenant, ct);
        if (response.StatusCode == HttpStatusCode.NoContent) return default;
        return await response.Content.ReadFromJsonAsync<TResponse>(Json, ct);
    }

    protected async Task PostAsync(string path, object? body, CancellationToken ct, Guid? tenant = null)
    {
        using var response = await SendAsync(HttpMethod.Post, path, body, tenant, ct);
    }

    protected async Task PutAsync(string path, object? body, CancellationToken ct, Guid? tenant = null)
    {
        using var response = await SendAsync(HttpMethod.Put, path, body, tenant, ct);
    }

    protected async Task DeleteAsync(string path, CancellationToken ct, Guid? tenant = null)
    {
        using var response = await SendAsync(HttpMethod.Delete, path, null, tenant, ct);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body, Guid? tenant, CancellationToken ct)
    {
        var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body, body.GetType(), options: Json) };
        if (tenant is not null) request.Options.Set(Security.ServiceRequestOptionsSecurity.TenantOverride, tenant);
        var response = await Http.SendAsync(request, ct);
        try
        {
            await EnsureSuccessAsync(response, ct);
            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
        finally
        {
            request.Dispose();
        }
    }

    private async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;
        string code = "remote_error", title = $"{service} returned {(int)response.StatusCode}.";
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Json, ct);
            if (problem.ValueKind == JsonValueKind.Object)
            {
                if (problem.TryGetProperty("code", out var c) && c.ValueKind == JsonValueKind.String) code = c.GetString()!;
                if (problem.TryGetProperty("title", out var t) && t.ValueKind == JsonValueKind.String) title = t.GetString()!;
            }
        }
        catch (JsonException) { }
        catch (NotSupportedException) { }
        throw new RemoteServiceExceptionDomain(service, (int)response.StatusCode, code, title);
    }
}
