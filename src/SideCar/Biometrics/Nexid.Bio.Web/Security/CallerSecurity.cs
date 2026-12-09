using System.Security.Claims;
using Nexid.Auth.Security;

namespace Nexid.Bio.Security;

/// <summary>Who is calling, for the operation log and the audit trail: <c>user:{id}</c>, <c>client:{id}</c> or <c>service:{name}</c>.</summary>
public static class CallerSecurity
{
    public static string Of(ClaimsPrincipal user)
    {
        if (user.FindFirst(NexidClaimsSecurity.Service)?.Value is { } service)
            return user.FindFirst(NexidClaimsSecurity.Actor)?.Value is { } actor ? $"user:{actor}" : $"service:{service}";
        var sub = user.FindFirst(NexidClaimsSecurity.Subject)?.Value;
        var client = user.FindFirst("client_id")?.Value ?? user.FindFirst("azp")?.Value;
        if (client is not null && (sub is null || sub == client)) return $"client:{client}";
        if (sub is not null && !Guid.TryParse(sub, out _)) return $"client:{sub}";
        return sub is not null ? $"user:{sub}" : "anonymous";
    }
}
