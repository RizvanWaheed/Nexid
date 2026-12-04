namespace Nexid.Common.Caching.Configuration;

/// <summary>
/// The shared cache of the identity services, the authorization services and the authorization SDK (configuration
/// section <c>Cache</c>). One section describes every supported cache:
/// <code>
/// Cache__Kind=AwsElastiCacheValkey
/// Cache__Endpoints__0=master.nexid.abc123.euw1.cache.amazonaws.com:6379
/// Cache__Authentication=AwsIam
/// Cache__User=nexid-services
/// Cache__AwsIam__CacheName=nexid
/// Cache__AwsIam__Region=eu-west-1
/// </code>
/// Without a <c>Cache</c> section, <c>ConnectionStrings:Redis</c> still selects a self-hosted Redis (as before 1.5).
/// </summary>
public sealed class CacheOptionsConfiguration
{
    public const string Section = "Cache";

    public CacheKindConfiguration Kind { get; set; } = CacheKindConfiguration.Memory;

    /// <summary><c>host:port</c> of each endpoint: the primary or configuration endpoint, the cluster discovery endpoint, or
    /// several nodes. The port defaults to the kind's usual port.</summary>
    public List<string> Endpoints { get; set; } = [];

    /// <summary>
    /// Redis kinds only: a complete StackExchange.Redis configuration string
    /// (<c>host:6380,ssl=true,password=…,abortConnect=false</c>), applied before the other settings, which override it.
    /// </summary>
    public string? Configuration { get; set; }

    /// <summary>TLS (in-transit encryption). Empty: the kind's default (on for every managed cache that offers it).</summary>
    public bool? UseTls { get; set; }

    /// <summary>PEM or DER file of the CA that signed the cache's server certificate, when it is not publicly trusted
    /// (Memorystore server CA, a private CA). Empty: the operating system's trust store.</summary>
    public string? CaCertificatePath { get; set; }

    /// <summary>Server name to validate on the certificate, when it differs from the endpoint host.</summary>
    public string? TlsServerName { get; set; }

    public CacheAuthenticationConfiguration Authentication { get; set; }

    /// <summary>ACL user (Redis 6+ / Valkey), the IAM-enabled ElastiCache user id, or empty for the default user.</summary>
    public string? User { get; set; }

    /// <summary>Password, AUTH string or access key. Keep it in a secret store (environment variable, Key Vault, Secrets
    /// Manager, Secret Manager, OCI Vault), not in appsettings.</summary>
    public string? Password { get; set; }

    public AwsIamOptionsConfiguration AwsIam { get; set; } = new();

    public EntraIdOptionsConfiguration EntraId { get; set; } = new();

    public MemcachedOptionsConfiguration Memcached { get; set; } = new();

    /// <summary>Logical database (standalone Redis only; clusters and Memcached have none).</summary>
    public int? Database { get; set; }

    public int ConnectTimeoutMilliseconds { get; set; } = 5000;

    /// <summary>Timeout of one cache operation.</summary>
    public int OperationTimeoutMilliseconds { get; set; } = 5000;

    /// <summary>The settings actually in force: <see cref="Authentication"/> and the kind's defaults resolved.</summary>
    public CacheAuthenticationConfiguration EffectiveAuthentication =>
        Authentication != CacheAuthenticationConfiguration.Default ? Authentication
        : string.IsNullOrEmpty(Password) ? CacheAuthenticationConfiguration.None
        : CacheAuthenticationConfiguration.Password;

    public bool EffectiveTls => UseTls ?? CacheProfileConfiguration.For(Kind).TlsByDefault;
}
