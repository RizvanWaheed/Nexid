using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Api.Adapters;
using Nexid.Protocol.Saml.Application.Features.Public.SamlSp;
using Nexid.Protocol.Saml.Application.Services;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Saml.Api.Endpoints.Public.SamlSp;

/// <summary>POST <c>/saml/{tenant}/sp/acs</c>: Assertion consumer service.</summary>
public sealed class AssertionConsumerServiceSamlSp : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/saml/{tenant}/sp");
        group.MapPost("/acs", Handle).DisableAntiforgery();
    }

    private static async Task<IResult> Handle(string tenant, HttpContext http, ITenantDirectoryTenancy tenants, ITenantContextTenancy tc, IOptions<NexidOptions> options,
        IDispatcherCqrs dispatcher, SamlMessageProtectorAdapters protector, TimeProvider time, CancellationToken ct)
    {
        var t = await SamlHttpAdapters.TenantAsync(tenant, tenants, tc, ct);
        var state = protector.UnprotectChallenge(http.Request.Cookies[SamlMessageProtectorAdapters.ChallengeCookie]);
        http.Response.Cookies.Delete(SamlMessageProtectorAdapters.ChallengeCookie, new CookieOptions { Path = $"/saml/{t.Slug}/sp", Secure = true, SameSite = SameSiteMode.None });
        // Unsolicited (IdP-initiated) responses are not accepted: they cannot be bound to a browser and enable login CSRF.
        if (state is null || state.TenantId != t.Id || state.ExpiresAt < time.GetUtcNow())
            return Results.Redirect($"/login?tenant={Uri.EscapeDataString(t.Slug)}&error=external_state");
        if (await SamlHttpAdapters.ReadAsync(http.Request, ct) is not { IsRequest: false } envelope)
            return Results.Redirect($"/login?tenant={Uri.EscapeDataString(t.Slug)}&error=external_failed");

        var outcome = await dispatcher.SendAsync(new AssertionConsumerServiceCommandSamlSp(t, SamlHttpAdapters.Urls(options, t), envelope, state), ct);
        var slug = Uri.EscapeDataString(t.Slug);
        var back = Uri.EscapeDataString(state.ReturnUrl);
        return outcome.Assertion is { } assertion
            ? Results.Redirect($"/login/complete?tenant={slug}&returnUrl={back}#assertion={assertion}")
            : Results.Redirect($"/login?tenant={slug}&error={outcome.Error}&returnUrl={back}");
    }
}
