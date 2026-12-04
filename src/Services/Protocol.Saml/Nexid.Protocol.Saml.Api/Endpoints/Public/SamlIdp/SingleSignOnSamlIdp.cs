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

/// <summary>GET | POST <c>/saml/{tenant}/sso</c>: Single sign-on (HTTP-Redirect).</summary>
public sealed class SingleSignOnSamlIdp : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/saml/{tenant}");
        group.MapMethods("/sso", [HttpMethods.Get, HttpMethods.Post], Handle).DisableAntiforgery();
    }

    private static async Task<IResult> Handle(string tenant, string? resume, HttpContext http, ITenantDirectoryTenancy tenants, ITenantContextTenancy tc,
        IOptions<NexidOptions> options, ICurrentUserSecurity me, IDispatcherCqrs dispatcher, SamlMessageProtectorAdapters protector, TimeProvider time, CancellationToken ct)
    {
        var t = await SamlHttpAdapters.TenantAsync(tenant, tenants, tc, ct);
        var self = $"/saml/{Uri.EscapeDataString(t.Slug)}/sso";

        SamlEnvelopeContracts envelope;
        DateTimeOffset receivedAt;
        if (resume is not null)
        {
            if (protector.UnprotectResume(resume) is not { } state) return SamlHttpAdapters.Error(http, "The sign-in request has expired. Return to the application and try again.");
            (envelope, receivedAt) = state;
        }
        else
        {
            if (await SamlHttpAdapters.ReadAsync(http.Request, ct) is not { IsRequest: true } inbound) return SamlHttpAdapters.Error(http, "No SAML AuthnRequest was received.");
            envelope = inbound;
            receivedAt = time.GetUtcNow();
            // Cross-site POST: the session cookie (SameSite=Lax) is absent. Re-enter as a top-level GET so it is sent.
            if (HttpMethods.IsPost(http.Request.Method))
                return Results.Redirect($"{self}?resume={Uri.EscapeDataString(protector.ProtectResume(envelope, receivedAt))}");
        }

        var outcome = await dispatcher.SendAsync(new SingleSignOnCommandSamlIdp(t, SamlHttpAdapters.Urls(options, t), envelope, receivedAt, SamlHttpAdapters.Session(me)), ct);
        return outcome.Kind switch
        {
            SsoOutcomeKindContracts.Respond => SamlHttpAdapters.Render(http, outcome.Outbound!),
            SsoOutcomeKindContracts.Error => SamlHttpAdapters.Error(http, outcome.Error!),
            _ => Results.Redirect(LoginUrl(t, $"{self}?resume={Uri.EscapeDataString(resume ?? protector.ProtectResume(envelope, receivedAt))}", outcome)),
        };
    }
}
