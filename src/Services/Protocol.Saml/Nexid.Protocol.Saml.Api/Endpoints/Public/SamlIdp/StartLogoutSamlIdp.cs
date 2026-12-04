using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Api.Adapters;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Features.Public.SamlIdp;
using Nexid.Protocol.Saml.Application.Services;
using Nexid.Common.Hosting;
using static Nexid.Protocol.Saml.Api.Endpoints.SamlIdentityProviderEndpointSupportPublic;

namespace Nexid.Protocol.Saml.Api.Endpoints.Public.SamlIdp;

/// <summary>GET <c>/saml/{tenant}/slo/start</c>: Start IdP-initiated logout.</summary>
public sealed class StartLogoutSamlIdp : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/saml/{tenant}");
        group.MapGet("/slo/start", Handle);
    }

    private static async Task<IResult> Handle(string tenant, string? returnUrl, HttpContext http, ITenantDirectoryTenancy tenants, ITenantContextTenancy tc,
        IOptions<NexidOptions> options, ICurrentUserSecurity me, IDispatcherCqrs dispatcher, CancellationToken ct)
    {
        var t = await SamlHttpAdapters.TenantAsync(tenant, tenants, tc, ct);
        var target = ApiResultsHosting.SafeReturnUrl(returnUrl, $"/login?tenant={Uri.EscapeDataString(t.Slug)}&loggedOut=1");
        if (!me.IsUser || me.SessionId is not Guid sid || me.TenantId != t.Id) return Results.Redirect(target);
        var outcome = await dispatcher.SendAsync(new StartLogoutCommandSamlIdp(t, SamlHttpAdapters.Urls(options, t), sid, target), ct);
        ExpireSessionCookie(http, options.Value);
        return SamlHttpAdapters.Render(http, outcome.Outbound!);
    }
}
