using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Nexid.Authz.Client;

public sealed class AuthzClient(HttpClient http, IOptions<AuthzClientOptions> options, TimeProvider time, ILogger<AuthzClient> logger) : IAuthzClient
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private static readonly ConcurrentDictionary<string, (AccessDecisionModel Decision, DateTimeOffset Expires)> Cache = new();

    public async Task<AccessDecisionModel> EvaluateAsync(AccessRequestModel request, CancellationToken ct = default)
    {
        var ttl = options.Value.DecisionCacheDuration;
        string? key = null;
        if (ttl > TimeSpan.Zero && request.Options?.Consistency is null)
        {
            key = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(request, Json)));
            if (Cache.TryGetValue(key, out var hit) && hit.Expires > time.GetUtcNow()) return hit.Decision;
        }

        try
        {
            using var response = await http.PostAsJsonAsync("access/v1/evaluation", request, Json, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Authorization request failed with {Status}; denying", (int)response.StatusCode);
                return AccessDecisionModel.Denied($"pdp_status_{(int)response.StatusCode}");
            }
            var decision = await response.Content.ReadFromJsonAsync<AccessDecisionModel>(Json, ct) ?? AccessDecisionModel.Denied("pdp_empty_response");
            if (key is not null)
            {
                if (Cache.Count > 10_000) Cache.Clear();
                Cache[key] = (decision, time.GetUtcNow().Add(ttl));
            }
            return decision;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Authorization service unreachable; denying");
            return AccessDecisionModel.Denied("pdp_unreachable");
        }
    }

    public async Task<BatchAccessResponseModel> EvaluateManyAsync(BatchAccessRequestModel request, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.PostAsJsonAsync("access/v1/evaluations", request, Json, ct);
            if (response.IsSuccessStatusCode && await response.Content.ReadFromJsonAsync<BatchAccessResponseModel>(Json, ct) is { } result) return result;
            logger.LogWarning("Batch authorization failed with {Status}; denying all", (int)response.StatusCode);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Authorization service unreachable; denying all");
        }
        return new BatchAccessResponseModel(request.Evaluations.Select(_ => AccessDecisionModel.Denied("pdp_unreachable")).ToList());
    }
}
