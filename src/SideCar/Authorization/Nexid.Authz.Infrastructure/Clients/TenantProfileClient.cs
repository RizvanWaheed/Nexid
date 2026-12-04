using System.Net.Http.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Nexid.Authz.Contracts;

namespace Nexid.Authz.Clients;

/// <summary>
/// The tenant's enabled access-control models, from the decision point (<c>/internal/v1/profile</c>). Cached for 30
/// seconds per tenant; when the decision point cannot be reached the last known profile is used for up to 15 minutes,
/// then the answer is unavailable (the model gate fails closed).
/// </summary>
public sealed class TenantProfileClient(HttpClient http, IMemoryCache cache, TimeProvider time, ILogger<TenantProfileClient> logger)
{
    public static readonly TimeSpan Fresh = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan Stale = TimeSpan.FromMinutes(15);

    private sealed record Entry(ProfileSummaryContracts Profile, DateTimeOffset FetchedAt);

    /// <summary>Null when the profile is unknown (decision point unreachable and nothing recent cached).</summary>
    public async Task<ProfileSummaryContracts?> GetAsync(Guid tenant, CancellationToken ct)
    {
        var key = "authz:profile:" + tenant.ToString("N");
        var now = time.GetUtcNow();
        if (cache.TryGetValue(key, out Entry? entry) && entry is not null && now - entry.FetchedAt < Fresh) return entry.Profile;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "internal/v1/profile");
            using var response = await http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            var profile = await response.Content.ReadFromJsonAsync<ProfileSummaryContracts>(AuthzJsonContracts.Options, ct)
                          ?? throw new HttpRequestException("Empty profile.");
            cache.Set(key, new Entry(profile, now), Stale);
            return profile;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            if (entry is not null && now - entry.FetchedAt < Stale)
            {
                logger.LogWarning(ex, "Access profile of tenant {Tenant} unavailable; using the copy from {At:O}", tenant, entry.FetchedAt);
                return entry.Profile;
            }
            logger.LogError(ex, "Access profile of tenant {Tenant} unavailable", tenant);
            return null;
        }
    }
}
