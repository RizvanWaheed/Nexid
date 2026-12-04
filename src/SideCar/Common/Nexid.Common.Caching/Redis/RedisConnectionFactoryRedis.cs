using System.Security.Authentication;
using Azure.Identity;
using Microsoft.Azure.StackExchangeRedis;
using Microsoft.Extensions.Logging;
using Nexid.Common.Caching.Configuration;
using StackExchange.Redis;

namespace Nexid.Common.Caching.Redis;

/// <summary>
/// Builds the StackExchange.Redis connection for any Redis-protocol cache kind: endpoints and default port, TLS with an
/// optional private CA, ACL user and password, or a token (ElastiCache IAM, Microsoft Entra ID, Google IAM). Cluster mode
/// (ElastiCache cluster mode, Azure OSS cluster policy, Azure Premium clustering, Memorystore Redis Cluster) is detected by
/// the client from the endpoint.
/// </summary>
public static class RedisConnectionFactoryRedis
{
    public static async Task<IConnectionMultiplexer> ConnectAsync(CacheOptionsConfiguration options, ILoggerFactory loggers,
        TimeProvider time, Action<IAsyncDisposable> track, CancellationToken ct = default)
    {
        var configuration = await BuildAsync(options, loggers, time, track, ct).ConfigureAwait(false);
        return await ConnectionMultiplexer.ConnectAsync(configuration).ConfigureAwait(false);
    }

    /// <summary>The client configuration (exposed for tests and diagnostics; it carries no secret beyond what was configured).</summary>
    public static async Task<ConfigurationOptions> BuildAsync(CacheOptionsConfiguration options, ILoggerFactory loggers,
        TimeProvider time, Action<IAsyncDisposable> track, CancellationToken ct = default)
    {
        var profile = CacheProfileConfiguration.For(options.Kind);
        var c = string.IsNullOrWhiteSpace(options.Configuration) ? new ConfigurationOptions() : ConfigurationOptions.Parse(options.Configuration);
        foreach (var text in options.Endpoints)
            if (EndpointConfiguration.TryParse(text, profile.DefaultPort, out var endpoint)) c.EndPoints.Add(endpoint.Host, endpoint.Port);

        c.AbortOnConnectFail = false;           // start even when the cache is briefly unreachable; reconnect in the background
        c.ConnectRetry = 3;
        c.ConnectTimeout = options.ConnectTimeoutMilliseconds;
        c.SyncTimeout = options.OperationTimeoutMilliseconds;
        c.AsyncTimeout = options.OperationTimeoutMilliseconds;
        c.KeepAlive = 60;
        c.ClientName ??= "nexid";
        c.LoggerFactory ??= loggers;
        if (options.Database is { } db) c.DefaultDatabase = db;

        if (options.EffectiveTls)
        {
            c.Ssl = true;
            c.SslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13;
            if (options.TlsServerName is { Length: > 0 } sni) c.SslHost = sni;
            if (options.CaCertificatePath is { Length: > 0 } ca) c.TrustIssuer(ca);
        }

        switch (options.EffectiveAuthentication)
        {
            case CacheAuthenticationConfiguration.Password:
                if (!string.IsNullOrEmpty(options.User)) c.User = options.User;
                c.Password = options.Password;
                break;
            case CacheAuthenticationConfiguration.AwsIam:
                await UseTokenAsync(c, new AwsIamTokenSourceRedis(options, time), options.User, loggers, track, ct).ConfigureAwait(false);
                break;
            case CacheAuthenticationConfiguration.GoogleIam:
                await UseTokenAsync(c, new GoogleIamTokenSourceRedis(), options.User, loggers, track, ct).ConfigureAwait(false);
                break;
            case CacheAuthenticationConfiguration.EntraId:
                // Microsoft.Azure.StackExchangeRedis acquires the token, renews it before expiry and re-authenticates the
                // open connections (AUTH), as Azure requires.
                var credential = options.EntraId.ManagedIdentityClientId is { Length: > 0 } clientId
                    ? new DefaultAzureCredential(new DefaultAzureCredentialOptions { ManagedIdentityClientId = clientId })
                    : new DefaultAzureCredential();
                await c.ConfigureForAzureWithTokenCredentialAsync(credential).ConfigureAwait(false);
                break;
        }
        return c;
    }

    private static async Task UseTokenAsync(ConfigurationOptions c, ICacheTokenSourceRedis source, string? user, ILoggerFactory loggers,
        Action<IAsyncDisposable> track, CancellationToken ct)
    {
        var refresher = new TokenRefresherRedis(c, source, user, loggers.CreateLogger<TokenRefresherRedis>());
        await refresher.StartAsync(ct).ConfigureAwait(false);
        track(refresher);
    }
}
