using Microsoft.AspNetCore.Mvc;
using Nexid.Auth.Federation.Infrastructure.Features.Public.ExternalLogins;
using Nexid.Auth.Federation.Infrastructure.Services;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Federation.Api.Endpoints.Public.ExternalLogins;

/// <summary>GET <c>/api/auth/external/{providerId:guid}</c>: Start sign-in with an identity provider.</summary>
public sealed class StartExternalLogins : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/external");
        group.MapGet("/{providerId:guid}", Handle);
    }

    /// <summary>HTTP edge: the handler builds the challenge; this stores it in the protected state cookie and redirects.</summary>
    private static async Task<IResult> Handle(Guid providerId, string? returnUrl, string? mode, [FromQuery(Name = "login_hint")] string? loginHint, HttpContext http, IDispatcherCqrs dispatcher,
        ChallengeStateProtectorServices protector, IHostEnvironment env, CancellationToken ct)
    {
        var start = await dispatcher.SendAsync(new StartCommandExternalLogins(providerId, returnUrl, mode, loginHint), ct);
        if (start.State is { } state)
        {
            var secure = http.Request.IsHttps || !env.IsDevelopment();
            http.Response.Cookies.Append(ChallengeStateProtectorServices.CookieName, protector.Protect(state), new CookieOptions
            {
                HttpOnly = true,
                Secure = secure,
                SameSite = secure ? SameSiteMode.None : SameSiteMode.Lax, // Sign in with Apple posts the callback cross-site
                Path = ChallengeStateProtectorServices.CookiePath,
                Expires = state.ExpiresAt,
                IsEssential = true,
            });
        }
        return Results.Redirect(start.RedirectUrl);
    }
}
