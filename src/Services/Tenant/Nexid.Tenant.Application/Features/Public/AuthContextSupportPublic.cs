using System.Text.Json;
using Microsoft.Extensions.Logging;
using Nexid.Auth.SharedKernel;

namespace Nexid.Tenant.Application.Features.Public;

/// <summary>
/// What the hosted login page shows: branding, the sign-in methods enabled for the tenant (filtered by plan and by the
/// target application's policy) and the application itself. Each method's service is queried in parallel; an unavailable
/// one is simply not offered.
/// </summary>
public static class AuthContextSupportPublic
{
    /// <summary>The login page stays usable when an optional method's service is down; the method is simply not offered.</summary>
    public static async Task<T> Degrade<T>(Task<T> task, T fallback, string service, ILogger logger)
    {
        try
        {
            return await task;
        }
        catch (Exception ex) when (ex is HttpRequestException or RemoteServiceExceptionDomain or TaskCanceledException)
        {
            logger.LogWarning("Login context: {Service} unavailable ({Message})", service, ex.Message);
            return fallback;
        }
    }
}
