using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Api.Adapters;
using Nexid.Protocol.Saml.Application.Features.Public.SamlFederation;
using Nexid.Protocol.Saml.Application.Services;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Saml.Api.Endpoints.Public.SamlFederation;

/// <summary>GET <c>/api/auth/saml/{idpId:guid}</c>: Start sign-in at an enterprise SAML identity provider.</summary>
public sealed class StartSamlFederation : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/saml");
        group.MapGet("/{idpId:guid}", Handle);
    }

    private static async Task<IResult> Handle(Guid idpId, string? returnUrl, HttpContext http, ITenantContextTenancy tc, IOptions<NexidOptions> options,
        IDispatcherCqrs dispatcher, SamlMessageProtectorAdapters protector, CancellationToken ct)
    {
        var tenant = tc.Require();
        var (outbound, state) = await dispatcher.SendAsync(new StartCommandSamlFederation(tenant, SamlHttpAdapters.Urls(options, tenant), idpId, ApiResultsHosting.SafeReturnUrl(returnUrl)), ct);
        // The IdP posts the response cross-site: the challenge cookie must be SameSite=None (hence Secure).
        http.Response.Cookies.Append(SamlMessageProtectorAdapters.ChallengeCookie, protector.ProtectChallenge(state), new CookieOptions
        {
            HttpOnly = true, Secure = true, SameSite = SameSiteMode.None, Path = $"/saml/{tenant.Slug}/sp", Expires = state.ExpiresAt, IsEssential = true,
        });
        return SamlHttpAdapters.Render(http, outbound);
    }
}
