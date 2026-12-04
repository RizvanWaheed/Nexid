using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Nexid.Gateway.Security;

/// <summary>Per-client-IP limits (after forwarded headers). Credentials and sign-up are throttled harder than the general API.</summary>
public static class RateLimitPoliciesSecurity
{
    public const string Api = "api";
    public const string Auth = "auth";
    public const string Token = "token";
    public const string Signup = "signup";

    /// <summary>Authorization decisions: enforcement points call once per request, often from one backend address.</summary>
    public const string Check = "check";

    public static IServiceCollection AddGatewayRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddPolicy(Api, http => Window(http, 600, TimeSpan.FromMinutes(1)));
            o.AddPolicy(Auth, http => Window(http, 30, TimeSpan.FromMinutes(1)));
            o.AddPolicy(Token, http => Window(http, 300, TimeSpan.FromMinutes(1)));
            o.AddPolicy(Signup, http => Window(http, 10, TimeSpan.FromMinutes(10)));
            o.AddPolicy(Check, http => Window(http, 12_000, TimeSpan.FromMinutes(1)));
        });

    private static RateLimitPartition<string> Window(HttpContext http, int permits, TimeSpan window) =>
        RateLimitPartition.GetSlidingWindowLimiter(http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new SlidingWindowRateLimiterOptions { PermitLimit = permits, Window = window, SegmentsPerWindow = 6, QueueLimit = 0 });
}
