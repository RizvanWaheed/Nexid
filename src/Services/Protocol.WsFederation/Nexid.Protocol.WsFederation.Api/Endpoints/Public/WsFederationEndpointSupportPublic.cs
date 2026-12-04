using System.Text;
using System.Text.Encodings.Web;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.Hosting;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.WsFederation.Api.Adapters;
using Nexid.Protocol.WsFederation.Application.Abstractions;
using Nexid.Protocol.WsFederation.Application.Contracts;
using Nexid.Protocol.WsFederation.Application.Services;
using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.WsFederation.Api.Endpoints;

/// <summary>WS-Federation 1.2 passive requestor profile: wsignin1.0, wsignout1.0 / wsignoutcleanup1.0 and federation metadata.</summary>
internal static class WsFederationEndpointSupportPublic
{
    internal const string AutoPostScript = "document.forms[0].submit();";

    internal static Task<TenantInfoTenancy> TenantAsync(string slug, ITenantDirectoryTenancy tenants, ITenantContextTenancy tc, CancellationToken ct) =>
        TenantResolutionTenancy.ResolveActiveAsync(slug, tenants, tc, ct);

    internal static IResult AutoPost(HttpContext http, string action, IReadOnlyDictionary<string, string> fields)
    {
        var html = HtmlEncoder.Default;
        var sb = new StringBuilder("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Signing in…</title></head><body><form method=\"post\" action=\"")
            .Append(html.Encode(action)).Append("\">");
        foreach (var (k, v) in fields) sb.Append("<input type=\"hidden\" name=\"").Append(html.Encode(k)).Append("\" value=\"").Append(html.Encode(v)).Append("\">");
        sb.Append("<noscript><button type=\"submit\">Continue</button></noscript></form><script>").Append(AutoPostScript).Append("</script></body></html>");
        var hash = Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(AutoPostScript)));
        http.Response.Headers.CacheControl = "no-store";
        http.Response.Headers.ContentSecurityPolicy =
            $"default-src 'none'; script-src 'sha256-{hash}'; form-action {new Uri(action).GetLeftPart(UriPartial.Authority)}; frame-ancestors 'none'";
        return Results.Content(sb.ToString(), "text/html; charset=utf-8");
    }

    /// <summary>Notifies participating RPs with wsignoutcleanup1.0 images, then continues to the target.</summary>
    internal static IResult SignOutPage(HttpContext http, WsFedSignOutPlanContracts plan)
    {
        if (plan.CleanupUrls.Count == 0) return Results.Redirect(plan.RedirectUrl);
        var html = HtmlEncoder.Default;
        var sb = new StringBuilder("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Signing out…</title>")
            .Append("<meta http-equiv=\"refresh\" content=\"2;url=").Append(html.Encode(plan.RedirectUrl)).Append("\"></head><body><p>Signing out…</p>");
        foreach (var url in plan.CleanupUrls) sb.Append("<img alt=\"\" width=\"1\" height=\"1\" src=\"").Append(html.Encode(url)).Append("\">");
        sb.Append("</body></html>");
        var origins = string.Join(' ', plan.CleanupUrls.Select(u => new Uri(u).GetLeftPart(UriPartial.Authority)).Distinct());
        http.Response.Headers.CacheControl = "no-store";
        http.Response.Headers.ContentSecurityPolicy = $"default-src 'none'; img-src {origins}; frame-ancestors 'none'";
        return Results.Content(sb.ToString(), "text/html; charset=utf-8");
    }

    internal static IResult ErrorPage(string message) =>
        Results.Content($"<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Sign-in error</title></head><body><h1>We couldn't complete the sign-in</h1><p>" +
                        $"{HtmlEncoder.Default.Encode(message)}</p></body></html>", "text/html; charset=utf-8", statusCode: StatusCodes.Status400BadRequest);
}
