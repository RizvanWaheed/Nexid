using Microsoft.Extensions.Options;

namespace Nexid.Common.Caching.Configuration;

/// <summary>Refuses, at start-up, combinations a cache does not support (IAM on the wrong cloud, TLS on Memorystore for
/// Memcached, a password on Memorystore for Valkey …) with a message that names the setting to change.</summary>
public sealed class CacheOptionsValidatorConfiguration : IValidateOptions<CacheOptionsConfiguration>
{
    public ValidateOptionsResult Validate(string? name, CacheOptionsConfiguration options)
    {
        var errors = Errors(options);
        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }

    public static IReadOnlyList<string> Errors(CacheOptionsConfiguration o)
    {
        var errors = new List<string>();
        if (!Enum.IsDefined(o.Kind)) return [$"Cache:Kind '{o.Kind}' is not a supported cache."];
        var profile = CacheProfileConfiguration.For(o.Kind);
        if (profile.Engine == CacheEngineConfiguration.Memory) return errors;

        if (o.Endpoints.Count == 0 && string.IsNullOrWhiteSpace(o.Configuration))
            errors.Add($"Cache:Endpoints is empty: set the {profile.DisplayName} endpoint (host:port).");
        foreach (var endpoint in o.Endpoints)
            if (!EndpointConfiguration.TryParse(endpoint, profile.DefaultPort, out _))
                errors.Add($"Cache:Endpoints entry '{endpoint}' is not host:port.");
        if (o.Configuration is { Length: > 0 } && profile.Engine != CacheEngineConfiguration.Redis)
            errors.Add("Cache:Configuration (a StackExchange.Redis string) applies to Redis-protocol caches only.");

        var auth = o.EffectiveAuthentication;
        if (!profile.Authentication.Contains(auth))
            errors.Add($"{profile.DisplayName} does not accept Cache:Authentication={auth}; supported: {string.Join(", ", profile.Authentication)}.");
        if (auth == CacheAuthenticationConfiguration.Password && string.IsNullOrEmpty(o.Password))
            errors.Add("Cache:Authentication=Password needs Cache:Password.");
        if (auth is CacheAuthenticationConfiguration.AwsIam or CacheAuthenticationConfiguration.EntraId or CacheAuthenticationConfiguration.GoogleIam
            && !string.IsNullOrEmpty(o.Password))
            errors.Add($"Cache:Password must be empty with Cache:Authentication={auth} (the token is the password).");
        if (auth == CacheAuthenticationConfiguration.AwsIam)
        {
            if (string.IsNullOrWhiteSpace(o.User)) errors.Add("Cache:Authentication=AwsIam needs Cache:User (the IAM-enabled ElastiCache user id).");
            if (string.IsNullOrWhiteSpace(o.AwsIam.CacheName)) errors.Add("Cache:Authentication=AwsIam needs Cache:AwsIam:CacheName.");
            if (string.IsNullOrWhiteSpace(o.AwsIam.Region) && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AWS_REGION")))
                errors.Add("Cache:Authentication=AwsIam needs Cache:AwsIam:Region (or AWS_REGION).");
            if (!o.EffectiveTls) errors.Add("ElastiCache IAM authentication requires in-transit encryption (Cache:UseTls).");
        }

        if (o.EffectiveTls && !profile.TlsSupported) errors.Add($"{profile.DisplayName} has no in-transit encryption: set Cache:UseTls=false.");
        if (o.CaCertificatePath is { Length: > 0 } ca && !File.Exists(ca)) errors.Add($"Cache:CaCertificatePath '{ca}' does not exist.");
        if (o.Database is not null && !profile.DatabasesSupported) errors.Add($"{profile.DisplayName} has no logical databases: remove Cache:Database.");
        if (profile.Engine == CacheEngineConfiguration.Memcached && !string.IsNullOrEmpty(o.User))
            errors.Add("Memcached has no user sign-in in Nexid's client: remove Cache:User and protect the nodes by network isolation.");
        if (o.ConnectTimeoutMilliseconds <= 0 || o.OperationTimeoutMilliseconds <= 0) errors.Add("Cache timeouts must be positive.");
        if (o.Memcached.MaxConnectionsPerNode is < 1 or > 1024) errors.Add("Cache:Memcached:MaxConnectionsPerNode must be 1–1024.");
        if (o.Memcached.DiscoveryIntervalSeconds < 5) errors.Add("Cache:Memcached:DiscoveryIntervalSeconds must be at least 5.");
        return errors;
    }
}
