using System.Text.Encodings.Web;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Domain;
using Nexid.Protocols.Saml.Core;
using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.Saml.Api.Adapters;

/// <summary>HTTP edge of the SAML bindings: reading envelopes, rendering redirects / auto-post forms, tenant resolution.</summary>
public static class SamlHttpAdapters
{
    public static async Task<SamlEnvelopeContracts?> ReadAsync(HttpRequest request, CancellationToken ct)
    {
        if (HttpMethods.IsPost(request.Method) && request.HasFormContentType)
        {
            var form = await request.ReadFormAsync(ct);
            var req = form["SAMLRequest"].FirstOrDefault();
            var msg = req ?? form["SAMLResponse"].FirstOrDefault();
            return string.IsNullOrEmpty(msg) ? null : new SamlEnvelopeContracts(SamlBindingType.Post, req is not null, msg, form["RelayState"].FirstOrDefault(), null);
        }
        var q = request.Query;
        var samlRequest = q["SAMLRequest"].FirstOrDefault();
        var message = samlRequest ?? q["SAMLResponse"].FirstOrDefault();
        return string.IsNullOrEmpty(message)
            ? null
            : new SamlEnvelopeContracts(SamlBindingType.Redirect, samlRequest is not null, message, q["RelayState"].FirstOrDefault(), request.QueryString.Value);
    }

    public static IResult Render(HttpContext http, SamlOutboundContracts outbound)
    {
        http.Response.Headers.CacheControl = "no-store";
        http.Response.Headers.Pragma = "no-cache";
        if (!outbound.IsPost) return Results.Redirect(outbound.Url);
        http.Response.Headers.ContentSecurityPolicy = SamlPostForm.ContentSecurityPolicy(outbound.Url);
        return Results.Content(SamlPostForm.Html(outbound.Url, outbound.Fields), "text/html; charset=utf-8");
    }

    public static IResult Error(HttpContext http, string message)
    {
        http.Response.Headers.CacheControl = "no-store";
        http.Response.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; frame-ancestors 'none'";
        var html = $"<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Sign-in error</title><style>body{{font-family:system-ui,sans-serif;max-width:40rem;margin:4rem auto;padding:0 1rem;color:#222}}</style></head>" +
                   $"<body><h1>We couldn't complete the sign-in</h1><p>{HtmlEncoder.Default.Encode(message)}</p><p><a href=\"/account\">Go to your account</a></p></body></html>";
        return Results.Content(html, "text/html; charset=utf-8", statusCode: StatusCodes.Status400BadRequest);
    }

    public static Task<TenantInfoTenancy> TenantAsync(string slug, ITenantDirectoryTenancy tenants, ITenantContextTenancy tenantContext, CancellationToken ct) =>
        TenantResolutionTenancy.ResolveActiveAsync(slug, tenants, tenantContext, ct);

    public static SamlUrlsContracts Urls(IOptions<NexidOptions> options, TenantInfoTenancy tenant) => SamlUrlsContracts.For(options.Value.PublicOriginUri, tenant.Slug);

    public static SessionFactsContracts? Session(ICurrentUserSecurity me) =>
        me.IsUser ? new SessionFactsContracts(me.UserId, me.TenantId, me.IsActingOnChildTenant, me.SessionId, me.Amr, me.AuthTime) : null;
}
