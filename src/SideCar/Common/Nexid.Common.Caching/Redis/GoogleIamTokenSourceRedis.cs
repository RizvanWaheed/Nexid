using Google.Apis.Auth.OAuth2;

namespace Nexid.Common.Caching.Redis;

/// <summary>
/// Google OAuth access tokens of the service account (Application Default Credentials: the attached service account on
/// GKE Workload Identity, Cloud Run or Compute Engine, or <c>GOOGLE_APPLICATION_CREDENTIALS</c>). The account needs the
/// role <c>roles/memorystore.dbConnectionUser</c> (Valkey) or <c>roles/redis.dbConnectionUser</c> (Redis Cluster).
/// </summary>
public sealed class GoogleIamTokenSourceRedis : ICacheTokenSourceRedis
{
    private const string Scope = "https://www.googleapis.com/auth/cloud-platform";
    private readonly Lazy<Task<ITokenAccess>> _credential = new(async () =>
        (await GoogleCredential.GetApplicationDefaultAsync().ConfigureAwait(false)).CreateScoped(Scope));

    /// <summary>Access tokens last an hour; the credential caches and refreshes them, so asking often is cheap.</summary>
    public TimeSpan RenewEvery => TimeSpan.FromMinutes(5);

    public async Task<string> GetTokenAsync(CancellationToken ct)
    {
        var credential = await _credential.Value.ConfigureAwait(false);
        return await credential.GetAccessTokenForRequestAsync(cancellationToken: ct).ConfigureAwait(false);
    }
}
