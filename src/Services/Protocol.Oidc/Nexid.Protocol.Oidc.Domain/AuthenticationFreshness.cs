namespace Nexid.Protocol.Oidc.Domain;

/// <summary>OIDC Core §3.1.2.1 max_age: the End-User must re-authenticate when the last authentication is older than max_age seconds.</summary>
public static class AuthenticationFreshness
{
    public static bool IsExceeded(DateTimeOffset? authTime, long? maxAgeSeconds, DateTimeOffset now) =>
        maxAgeSeconds is long maxAge && (authTime ?? DateTimeOffset.MinValue).AddSeconds(maxAge) < now;
}
