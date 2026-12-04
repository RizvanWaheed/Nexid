namespace Nexid.Common.Caching.Configuration;

/// <summary>How the services sign in to the cache (configuration key <c>Cache:Authentication</c>).</summary>
public enum CacheAuthenticationConfiguration
{
    /// <summary><see cref="Password"/> when <c>Cache:Password</c> is set, otherwise <see cref="None"/>.</summary>
    Default = 0,

    /// <summary>No AUTH (network isolation only).</summary>
    None,

    /// <summary>AUTH with a password (Redis AUTH string, Azure access key) or an ACL user and password (<c>Cache:User</c>).</summary>
    Password,

    /// <summary>ElastiCache IAM: a SigV4-signed token for an IAM-enabled ElastiCache user, renewed before its 15 minutes run out.</summary>
    AwsIam,

    /// <summary>Microsoft Entra ID: an access token of the service's managed identity, service principal or developer sign-in.</summary>
    EntraId,

    /// <summary>Google IAM: an OAuth access token of the service account (Application Default Credentials).</summary>
    GoogleIam,
}
