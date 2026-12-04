using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Security;
using Nexid.Protocol.OAuth.Application.Services;
using Nexid.Protocols.OpenIddict;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Nexid.Protocol.OAuth.Api.Controllers;

/// <summary>
/// RFC 8628 end-user verification. GET validates the user code and sends the signed-in user to the SPA confirmation page
/// (/device), which shows the application and posts the decision back here as a top-level form (SameSite=Lax cookie).
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
[Authorize(Policy = PoliciesSecurity.Edge)]
public sealed class DeviceVerificationController(ICurrentUserSecurity me, GrantEvaluatorServices grants, IAppRegistryClientClientContracts apps,
    IOpenIddictScopeManager scopeManager, IAuditPublisherAuditing audit, TimeProvider time) : Controller
{
    [HttpGet("~/connect/verify")]
    public async Task<IActionResult> Show(CancellationToken ct)
    {
        var request = HttpContext.GetOpenIddictServerRequest() ?? throw new InvalidOperationException("The OAuth request cannot be retrieved.");
        if (!me.IsUser) return Redirect($"/login?returnUrl={Uri.EscapeDataString(Request.Path + Request.QueryString)}");
        if (string.IsNullOrEmpty(request.UserCode)) return Redirect("/device");

        var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        if (result.Principal is not { } device) return Redirect($"/device?error=invalid_code");
        var clientId = device.GetPresenters().FirstOrDefault();
        var app = await AppAsync(clientId, ct);
        return Redirect($"/device?user_code={Uri.EscapeDataString(request.UserCode)}&app={Uri.EscapeDataString(app?.DisplayName ?? clientId ?? "")}" +
                        $"&scopes={Uri.EscapeDataString(string.Join(' ', device.GetScopes()))}");
    }

    [HttpPost("~/connect/verify"), IgnoreAntiforgeryToken]
    public async Task<IActionResult> Decide([FromForm] string? decision, CancellationToken ct)
    {
        if (!me.IsUser) return Redirect("/login?returnUrl=%2Fdevice");
        var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        if (result.Principal is not { } device) return Redirect("/device?error=invalid_code");
        var clientId = device.GetPresenters().FirstOrDefault();

        if (decision != "approve" || await grants.EnterClientTenantAsync(clientId, ct) is not { } client || client.Tenant.Id != me.TenantId)
            return Forbid(authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                properties: new AuthenticationProperties { RedirectUri = "/device?status=denied" });

        var scopes = device.GetScopes();
        var verdict = await apps.DecideAsync(client.ApplicationId, new AppPolicyRequestContracts(me.UserId, me.Amr, scopes, false), ct);
        if (verdict.Outcome == PolicyOutcomesContracts.MfaRequired)
            return Redirect($"/login/mfa?returnUrl={Uri.EscapeDataString("/device?status=retry")}");
        if (!verdict.IsAllowed)
            return Forbid(authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                properties: new AuthenticationProperties { RedirectUri = $"/device?status=denied&reason={verdict.Reason}" });

        var principal = TokenPrincipalFactory.Create(verdict, scopes, await TokenPrincipalFactory.ResourcesAsync(scopeManager, scopes, ct),
            me.SessionId?.ToString(), me.Amr, me.AuthTime ?? time.GetUtcNow());
        await audit.RecordAsync(new AuditEntryAuditing("oauth.device.approved") { TargetType = "application", TargetId = client.ApplicationId.ToString(), Data = new { clientId, scopes } }, ct);
        return SignIn(principal, new AuthenticationProperties { RedirectUri = "/device?status=approved" }, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    private async Task<ApplicationInfoDtoContracts?> AppAsync(string? clientId, CancellationToken ct)
    {
        if (await grants.EnterClientTenantAsync(clientId, ct) is not { } client) return null;
        return await apps.GetAsync(client.ApplicationId, ct);
    }
}
