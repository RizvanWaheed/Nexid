using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Session.Application.Abstractions;

namespace Nexid.Session.Api.Adapters;

/// <summary>The opaque session cookie. Only this service writes it; the gateway reads and introspects it.</summary>
public sealed class SessionCookieAdapters(IHttpContextAccessor accessor, IOptions<NexidOptions> options, IHostEnvironment env) : ISessionCookieAbstractions
{
    private HttpContext Http => accessor.HttpContext ?? throw new InvalidOperationException("No HTTP context.");
    private string Name => options.Value.SessionCookieName;

    public string? Read() => Http.Request.Cookies[Name];

    public void Write(string token, DateTimeOffset? expires) =>
        Http.Response.Cookies.Append(Name, token, Options(expires));

    public void Clear() => Http.Response.Cookies.Delete(Name, Options(null));

    private CookieOptions Options(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = Http.Request.IsHttps || !env.IsDevelopment(),
        SameSite = SameSiteMode.Lax, // must survive top-level redirects from relying parties to /connect/authorize
        Path = "/",
        Expires = expires,
        IsEssential = true,
    };
}
