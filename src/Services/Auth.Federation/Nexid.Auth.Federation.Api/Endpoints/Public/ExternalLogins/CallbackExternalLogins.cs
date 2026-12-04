using Nexid.Auth.Federation.Infrastructure.Features.Public.ExternalLogins;
using Nexid.Auth.Federation.Infrastructure.Services;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Federation.Api.Endpoints.Public.ExternalLogins;

/// <summary>GET | POST <c>/api/auth/external/callback</c>: Identity provider callback.</summary>
public sealed class CallbackExternalLogins : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/external");
        group.MapMethods("/callback", [HttpMethods.Get, HttpMethods.Post], Handle).DisableAntiforgery();
    }

    /// <summary>HTTP edge: reads the callback parameters and the one-time state cookie, then redirects to where the handler decides.</summary>
    private static async Task<IResult> Handle(HttpContext http, IDispatcherCqrs dispatcher, ChallengeStateProtectorServices protector, CancellationToken ct)
    {
        var form = http.Request.HasFormContentType ? await http.Request.ReadFormAsync(ct) : null;
        string? Param(string name) => form?[name].FirstOrDefault() ?? http.Request.Query[name].FirstOrDefault();

        var state = protector.Unprotect(http.Request.Cookies[ChallengeStateProtectorServices.CookieName]);
        http.Response.Cookies.Delete(ChallengeStateProtectorServices.CookieName, new CookieOptions { Path = ChallengeStateProtectorServices.CookiePath });

        var redirect = await dispatcher.SendAsync(new CallbackCommandExternalLogins(state, Param("state"), Param("code"), Param("user"), Param("error")), ct);
        return Results.Redirect(redirect);
    }
}
