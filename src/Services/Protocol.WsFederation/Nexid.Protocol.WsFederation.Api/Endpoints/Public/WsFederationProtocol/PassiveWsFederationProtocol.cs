using System.Text;
using System.Text.Encodings.Web;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.WsFederation.Api.Adapters;
using Nexid.Protocol.WsFederation.Application.Abstractions;
using Nexid.Protocol.WsFederation.Application.Contracts;
using Nexid.Protocol.WsFederation.Application.Features.Public.WsFederationProtocol;
using Nexid.Protocol.WsFederation.Application.Services;
using Nexid.Auth.SharedKernel;
using Nexid.Common.Hosting;
using static Nexid.Protocol.WsFederation.Api.Endpoints.WsFederationEndpointSupportPublic;

namespace Nexid.Protocol.WsFederation.Api.Endpoints.Public.WsFederationProtocol;

/// <summary>GET | POST <c>/wsfed/{tenant}</c>: Passive sign-in / sign-out.</summary>
public sealed class PassiveWsFederationProtocol : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/wsfed/{tenant}");
        group.MapMethods("/", [HttpMethods.Get, HttpMethods.Post], Handle).DisableAntiforgery();
    }

    private static async Task<IResult> Handle(string tenant, HttpContext http, ITenantDirectoryTenancy tenants, ITenantContextTenancy tc, IOptions<NexidOptions> options,
        ICurrentUserSecurity me, IDispatcherCqrs dispatcher, FreshnessProtectorAdapters freshness, TimeProvider time, CancellationToken ct)
    {
        var t = await TenantAsync(tenant, tenants, tc, ct);
        var p = http.Request.HasFormContentType ? (await http.Request.ReadFormAsync(ct)).ToDictionary(k => k.Key, v => v.Value.ToString())
            : http.Request.Query.ToDictionary(k => k.Key, v => v.Value.ToString());
        string? P(string name) => p.TryGetValue(name, out var v) && v.Length > 0 ? v : null;
        var urls = WsFedUrlsContracts.For(options.Value.PublicOriginUri, t.Slug);

        switch (P("wa"))
        {
            case "wsignin1.0":
            {
                var receivedAt = freshness.Unprotect(P(FreshnessProtectorAdapters.Parameter)) ?? time.GetUtcNow();
                var session = me.IsUser ? new WsFedSessionContracts(me.UserId, me.TenantId, me.IsActingOnChildTenant, me.SessionId, me.Amr, me.AuthTime) : null;
                var request = new WsFedSignInRequestContracts(P("wtrealm"), P("wreply"), P("wctx"), int.TryParse(P("wfresh"), out var f) ? f : null, P("wauth"));
                var outcome = await dispatcher.SendAsync(new SignInCommandWsFederationProtocol(t, urls, request, session, receivedAt), ct);
                switch (outcome.Kind)
                {
                    case WsFedOutcomeKindContracts.Respond:
                        return AutoPost(http, outcome.ReplyUrl!, outcome.Fields!);
                    case WsFedOutcomeKindContracts.Error:
                        return ErrorPage(outcome.Error!);
                }
                // Re-enter after sign-in with the same parameters (plus protected arrival time and the app for the login page).
                var resume = p.Where(kv => kv.Key is not (FreshnessProtectorAdapters.Parameter or "nexid_app")).ToDictionary(kv => kv.Key, kv => (string?)kv.Value);
                resume[FreshnessProtectorAdapters.Parameter] = freshness.Protect(receivedAt);
                resume["nexid_app"] = outcome.ApplicationId?.ToString();
                var returnUrl = $"/wsfed/{Uri.EscapeDataString(t.Slug)}" + QueryString.Create(resume);
                var page = outcome.Kind == WsFedOutcomeKindContracts.Mfa ? "/login/mfa" : "/login";
                var login = $"{page}?tenant={Uri.EscapeDataString(t.Slug)}&returnUrl={Uri.EscapeDataString(returnUrl)}";
                return Results.Redirect(outcome.Kind == WsFedOutcomeKindContracts.ForcedLogin ? login + "&force=1" : login);
            }
            case "wsignout1.0":
            {
                var fallback = $"/login?tenant={Uri.EscapeDataString(t.Slug)}&loggedOut=1";
                var plan = await dispatcher.SendAsync(new SignOutCommandWsFederationProtocol(me.IsUser && me.TenantId == t.Id ? me.SessionId : null, P("wtrealm"), P("wreply"), fallback), ct);
                http.Response.Cookies.Delete(options.Value.SessionCookieName, new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Lax, Path = "/" });
                return SignOutPage(http, plan);
            }
            case "wsignoutcleanup1.0":
                // Nexid is the STS, not an RP: nothing to clean up locally.
                return Results.Ok();
            default:
                return ErrorPage("Unsupported WS-Federation action (wa).");
        }
    }
}
