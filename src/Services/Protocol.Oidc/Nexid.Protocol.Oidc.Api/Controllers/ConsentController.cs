using System.Collections.Immutable;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Protocol.Oidc.Application.Contracts;
using Nexid.Protocols.OpenIddict.Audiences;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Nexid.Protocol.Oidc.Api.Controllers;

/// <summary>
/// Consent for third-party OpenID Connect applications (those with "Ask users for consent"): the consent screen's data,
/// the user's decision (stored as a permanent OpenIddict authorization), and the user's list of connected applications,
/// where a grant can be revoked together with every token issued under it.
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
[Authorize(Policy = PoliciesSecurity.User)]
public sealed class ConsentController(
    IOpenIddictApplicationManager applicationManager,
    IOpenIddictAuthorizationManager authorizationManager,
    IOpenIddictTokenManager tokenManager,
    IOpenIddictScopeManager scopeManager,
    IAppRegistryClientClientContracts apps,
    ICurrentUserSecurity me,
    IAuditPublisherAuditing audit,
    TimeProvider time) : Controller
{
    [HttpGet("~/api/auth/consent")]
    public async Task<IActionResult> Get([FromQuery(Name = "client_id")] string clientId, [FromQuery] string? scope, [FromQuery] string[]? resource, CancellationToken ct)
    {
        var app = await AppAsync(clientId, ct);
        if (app is null) return NotFound(new { title = "Unknown application.", code = "unknown_client", status = 404 });
        var client = await applicationManager.FindByClientIdAsync(clientId, ct);
        if (client is null) return NotFound(new { title = "Unknown application.", code = "unknown_client", status = 404 });

        var requested = (scope ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal).ToList();
        var granted = new HashSet<string>(StringComparer.Ordinal);
        await foreach (var a in authorizationManager.FindAsync(me.UserId.ToString(), await applicationManager.GetIdAsync(client, ct), Statuses.Valid, AuthorizationTypes.Permanent,
                           ImmutableArray<string>.Empty, ct))
            foreach (var s in await authorizationManager.GetScopesAsync(a, ct)) granted.Add(s);

        var scopes = new List<ConsentScopeViewContracts>();
        foreach (var name in requested)
        {
            var entry = await scopeManager.FindByNameAsync(name, ct);
            scopes.Add(entry is null
                ? new ConsentScopeViewContracts(name, null, null)
                : new ConsentScopeViewContracts(name, await scopeManager.GetDisplayNameAsync(entry, ct), await scopeManager.GetDescriptionAsync(entry, ct)));
        }
        // RFC 8707: the APIs the application asks to reach on the user's behalf, by the names the organisation gave them.
        var settings = await applicationManager.GetSettingsAsync(client, ct);
        var names = ResourceGrantAudiences.ParseNames(settings.TryGetValue(ResourceGrantAudiences.NamesSettingKey, out var json) ? json : null);
        var resources = (resource ?? []).Select(ResourceGrantAudiences.Normalize).OfType<string>().Distinct(StringComparer.Ordinal)
            .Select(r => new ConsentResourceViewContracts(r, names.GetValueOrDefault(r))).ToList();
        return Ok(new ConsentRequestViewContracts(clientId, app.DisplayName, app.LogoUrl, app.PrivacyPolicyUrl, app.TermsUrl, scopes,
            requested.Where(granted.Contains).ToList(), resources));
    }

    [HttpPost("~/api/auth/consent")]
    public async Task<IActionResult> Decide([FromBody] ConsentDecisionContracts decision, CancellationToken ct)
    {
        var app = await AppAsync(decision.ClientId, ct);
        var client = app is null ? null : await applicationManager.FindByClientIdAsync(decision.ClientId, ct);
        if (app is null || client is null) return NotFound(new { title = "Unknown application.", code = "unknown_client", status = 404 });
        var scopes = decision.Scopes.Where(s => !string.IsNullOrWhiteSpace(s)).Distinct(StringComparer.Ordinal).ToImmutableArray();

        await audit.RecordAsync(new AuditEntryAuditing(decision.Allow ? "oidc.consent.granted" : "oidc.consent.denied", decision.Allow ? AuditOutcomeDomain.Success : AuditOutcomeDomain.Failure)
        {
            ActorType = "user", ActorId = me.UserId.ToString(), TargetType = "application", TargetId = app.Id.ToString(), Data = new { decision.ClientId, scopes },
        }, ct);
        if (!decision.Allow) return NoContent();

        var identity = new ClaimsIdentity("consent", Claims.Name, Claims.Role);
        identity.AddClaim(new Claim(Claims.Subject, me.UserId.ToString()));
        var principal = new ClaimsPrincipal(identity);
        principal.SetScopes(scopes);
        principal.SetCreationDate(time.GetUtcNow());
        await authorizationManager.CreateAsync(principal, me.UserId.ToString(), (await applicationManager.GetIdAsync(client, ct))!, AuthorizationTypes.Permanent, scopes, ct);
        return NoContent();
    }

    [HttpGet("~/api/account/connected-apps")]
    public async Task<IActionResult> Connected(CancellationToken ct)
    {
        var result = new List<ConnectedAppViewContracts>();
        await foreach (var a in authorizationManager.FindBySubjectAsync(me.UserId.ToString(), ct))
        {
            if (await authorizationManager.GetStatusAsync(a, ct) != Statuses.Valid || await authorizationManager.GetTypeAsync(a, ct) != AuthorizationTypes.Permanent) continue;
            var appStoreId = await authorizationManager.GetApplicationIdAsync(a, ct);
            var client = appStoreId is null ? null : await applicationManager.FindByIdAsync(appStoreId, ct);
            var clientId = client is null ? null : await applicationManager.GetClientIdAsync(client, ct);
            if (clientId is null) continue;
            var app = await AppAsync(clientId, ct);
            if (app is null) continue;
            result.Add(new ConnectedAppViewContracts((await authorizationManager.GetIdAsync(a, ct))!, clientId, app.DisplayName, app.LogoUrl,
                [.. await authorizationManager.GetScopesAsync(a, ct)], await authorizationManager.GetCreationDateAsync(a, ct), app.RequireConsent));
        }
        // One row per application: its grants are merged.
        var merged = result.GroupBy(r => r.ClientId).Select(g => g.OrderByDescending(r => r.GrantedAt).First() with
        {
            Scopes = g.SelectMany(r => r.Scopes).Distinct(StringComparer.Ordinal).ToList(),
        }).OrderBy(r => r.Application, StringComparer.CurrentCultureIgnoreCase).ToList();
        return Ok(merged);
    }

    /// <summary>Revokes every grant the user gave the application, and the tokens issued under them.</summary>
    [HttpDelete("~/api/account/connected-apps/{clientId}")]
    public async Task<IActionResult> Revoke(string clientId, CancellationToken ct)
    {
        var app = await AppAsync(clientId, ct);
        var client = app is null ? null : await applicationManager.FindByClientIdAsync(clientId, ct);
        if (app is null || client is null) return NotFound(new { title = "Unknown application.", code = "unknown_client", status = 404 });
        var storeId = await applicationManager.GetIdAsync(client, ct);
        var revoked = 0;
        await foreach (var a in authorizationManager.FindAsync(me.UserId.ToString(), storeId, status: null, type: null, scopes: null, ct))
        {
            var id = await authorizationManager.GetIdAsync(a, ct);
            if (await authorizationManager.TryRevokeAsync(a, ct)) revoked++;
            if (id is not null) await tokenManager.RevokeByAuthorizationIdAsync(id, ct);
        }
        await audit.RecordAsync(new AuditEntryAuditing("oidc.consent.revoked")
        {
            ActorType = "user", ActorId = me.UserId.ToString(), TargetType = "application", TargetId = app.Id.ToString(), Data = new { clientId, grants = revoked },
        }, ct);
        return NoContent();
    }

    /// <summary>The application, only if it belongs to the user's organisation.</summary>
    private async Task<Nexid.Auth.Contracts.ApplicationInfoDtoContracts?> AppAsync(string clientId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(clientId)) return null;
        var app = await apps.GetByProtocolKeyAsync(AppProtocolDomain.Oidc, clientId, ct);
        return app is not null && app.TenantId == me.TenantId ? app : null;
    }
}
