using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Nexid.Auth.Kerberos.Application.Contracts;
using Nexid.Auth.Kerberos.Application.Features.Public.KerberosSignIn;
using Nexid.Auth.Kerberos.Application.Services;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Tenancy;
using Nexid.Common.Hosting;
using static Nexid.Auth.Kerberos.Api.Endpoints.KerberosEndpointSupportCommon;

namespace Nexid.Auth.Kerberos.Api.Endpoints.Public.KerberosSignIn;

/// <summary>GET <c>/api/auth/kerberos</c>: Windows integrated sign-in (SPNEGO).</summary>
public sealed class SignInKerberosSignIn : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/kerberos");
        group.MapGet("/", Handle);
    }

    private static async Task<IResult> Handle(string? returnUrl, HttpContext http, ITenantContextTenancy tc, IDispatcherCqrs dispatcher, CancellationToken ct)
    {
        var tenant = tc.Require();
        var slug = Uri.EscapeDataString(tenant.Slug);
        var back = Uri.EscapeDataString(ApiResultsHosting.SafeReturnUrl(returnUrl));
        var failUrl = $"/login?tenant={slug}&error=kerberos_unavailable&returnUrl={back}";

        var result = await http.AuthenticateAsync(Scheme);
        if (!result.Succeeded)
        {
            if (http.Request.Headers.Authorization.ToString().StartsWith("Negotiate ", StringComparison.OrdinalIgnoreCase))
                return Results.Redirect(failUrl); // a ticket was presented but rejected (wrong SPN, clock skew, unknown realm key)
            await http.ChallengeAsync(Scheme);
            http.Response.ContentType = "text/html; charset=utf-8";
            http.Response.Headers.ContentSecurityPolicy = "default-src 'none'";
            var url = HtmlEncoder.Default.Encode(failUrl);
            await http.Response.WriteAsync($"<!DOCTYPE html><html><head><meta charset=\"utf-8\"><meta http-equiv=\"refresh\" content=\"0;url={url}\">" +
                                           $"<title>Windows sign-in</title></head><body><a href=\"{url}\">Continue</a></body></html>", ct);
            return Results.Empty;
        }

        var outcome = await dispatcher.SendAsync(new SignInCommandKerberosSignIn(result.Principal?.Identity?.Name), ct);
        return outcome.Assertion is { } assertion
            ? Results.Redirect($"/login/complete?tenant={slug}&returnUrl={back}#assertion={assertion}")
            : Results.Redirect($"/login?tenant={slug}&error={outcome.Error}&returnUrl={back}");
    }
}
