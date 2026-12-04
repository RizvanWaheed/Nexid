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

/// <summary>GET <c>/saml/{tenant}/sso/init/{appId:guid}</c>: IdP-initiated single sign-on.</summary>
public sealed class IdpInitiatedSignOnSamlIdp : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/saml/{tenant}");
        group.MapGet("/sso/init/{appId:guid}", Handle);
    }

    private static async Task<IResult> Handle(string tenant, Guid appId, string? relayState, HttpContext http, ITenantDirectoryTenancy tenants, ITenantContextTenancy tc,
        IOptions<NexidOptions> options, ICurrentUserSecurity me, IDispatcherCqrs dispatcher, CancellationToken ct)
    {
        var t = await SamlHttpAdapters.TenantAsync(tenant, tenants, tc, ct);
        var outcome = await dispatcher.SendAsync(new IdpInitiatedSignOnCommandSamlIdp(t, SamlHttpAdapters.Urls(options, t), appId, relayState, SamlHttpAdapters.Session(me)), ct);
        return outcome.Kind switch
        {
            SsoOutcomeKindContracts.Respond => SamlHttpAdapters.Render(http, outcome.Outbound!),
            SsoOutcomeKindContracts.Error => SamlHttpAdapters.Error(http, outcome.Error!),
            _ => Results.Redirect(LoginUrl(t, http.Request.Path + http.Request.QueryString, outcome)),
        };
    }
}
