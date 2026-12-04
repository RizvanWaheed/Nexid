namespace Nexid.Common.Caching.Redis;

/// <summary>A short-lived credential used as the Redis AUTH password (ElastiCache IAM token, Google access token).</summary>
public interface ICacheTokenSourceRedis
{
    /// <summary>A token valid for at least the next few minutes.</summary>
    Task<string> GetTokenAsync(CancellationToken ct);

    /// <summary>How long before expiry the token is renewed in the background.</summary>
    TimeSpan RenewEvery { get; }
}
