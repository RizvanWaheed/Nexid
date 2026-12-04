using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;

namespace Nexid.Gateway.Context;

/// <summary>
/// Validates the opaque session cookie with the Session service. Positive results are cached for a few seconds per replica,
/// which bounds the revocation delay to that window while keeping the Session service off the hot path.
/// </summary>
public sealed class SessionResolverContext(SessionClient sessions, IMemoryCache cache, IOptions<NexidOptions> options, ILogger<SessionResolverContext> logger)
{
    private static readonly TimeSpan PositiveTtl = TimeSpan.FromSeconds(5);

    public async Task<SessionIntrospectionContracts?> ResolveAsync(HttpContext http)
    {
        var token = http.Request.Cookies[options.Value.SessionCookieName];
        if (string.IsNullOrEmpty(token) || token.Length > 256) return null;

        var key = "session:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        if (cache.TryGetValue(key, out SessionIntrospectionContracts? cached)) return cached;

        SessionIntrospectionContracts? result;
        try
        {
            result = await sessions.IntrospectAsync(token, http.RequestAborted);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or Nexid.Auth.SharedKernel.RemoteServiceExceptionDomain
                                   && !http.RequestAborted.IsCancellationRequested)
        {
            // Fail closed: without the Session service the request proceeds anonymously.
            logger.LogWarning("Session introspection unavailable: {Message}", ex.Message);
            return null;
        }

        if (result is { Active: true })
        {
            cache.Set(key, result, PositiveTtl);
            return result;
        }
        return null;
    }
}
