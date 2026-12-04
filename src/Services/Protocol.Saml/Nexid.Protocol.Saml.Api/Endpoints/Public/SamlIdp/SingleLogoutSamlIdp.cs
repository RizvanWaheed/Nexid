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

/// <summary>GET | POST <c>/saml/{tenant}/slo</c>: Single logout (HTTP-Redirect).</summary>
public sealed class SingleLogoutSamlIdp : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/saml/{tenant}");
        group.MapMethods("/slo", [HttpMethods.Get, HttpMethods.Post], Handle).DisableAntiforgery();
    }

    private static async Task<IResult> Handle(string tenant, HttpContext http, ITenantDirectoryTenancy tenants, ITenantContextTenancy tc, IOptions<NexidOptions> options,
        IDispatcherCqrs dispatcher, CancellationToken ct)
    {
        var t = await SamlHttpAdapters.TenantAsync(tenant, tenants, tc, ct);
        if (await SamlHttpAdapters.ReadAsync(http.Request, ct) is not { } envelope) return SamlHttpAdapters.Error(http, "No SAML logout message was received.");
        var outcome = await dispatcher.SendAsync(new SingleLogoutCommandSamlIdp(t, SamlHttpAdapters.Urls(options, t), envelope), ct);
        if (outcome.Outbound is null) return SamlHttpAdapters.Error(http, outcome.Error ?? "Logout failed.");
        ExpireSessionCookie(http, options.Value);
        return SamlHttpAdapters.Render(http, outcome.Outbound);
    }
}
