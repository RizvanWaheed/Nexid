using Nexid.Protocol.OAuth.Application.Options;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.OAuth.Application.Abstractions;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.OAuth.Application.Services;

/// <summary>OAuth 2.0 / OIDC client registrations of applications.</summary>
public sealed class OAuthClientService(IOAuthDbContextAbstractions db, IClientRegistrationStoreAbstractions store, IAppRegistryClientClientContracts apps, ITenantContextTenancy tenantContext,
    IAuditPublisherAuditing audit, ApiResourceService resources, IOptions<CibaOptions> cibaOptions)
{
    public async Task<OAuthClientRegisteredContracts> RegisterAsync(Guid applicationId, string tenantSlug, string displayName, CreateOAuthClientInputContracts input,
        string? requestedClientId, CancellationToken ct)
    {
        RedirectUriPolicy.Validate(input.Kind, input.RedirectUris, input.PostLogoutRedirectUris);
        if (await db.Clients.FirstOrDefaultAsync(c => c.ApplicationId == applicationId, ct) is { } existing)
            return new OAuthClientRegisteredContracts(existing.ClientId, null); // idempotent for saga retries

        var clientId = requestedClientId ?? $"{tenantSlug}-{SecretGeneratorSecurity.Generate(8).ToLowerInvariant().Replace("_", "x").Replace("-", "y")}";
        if (await store.ExistsAsync(clientId, ct)) throw new ConflictExceptionDomain($"Client id '{clientId}' already exists.");

        AuthorizationScopePolicy.Validate(input.AuthorizationScopes);
        var settings = new OAuthSettingsInputContracts(input.RedirectUris, input.PostLogoutRedirectUris, input.AllowRefreshTokens, input.AllowDeviceFlow,
            input.AuthorizationScopes);
        var (storeId, secret) = await store.CreateAsync(clientId, displayName, input.Kind, settings, ct);
        var client = new OAuthClient
        {
            TenantId = tenantContext.Require().Id, ApplicationId = applicationId, ClientId = clientId, Kind = input.Kind, OpenIddictApplicationId = storeId,
        };
        db.Clients.Add(client);
        try
        {
            await db.SaveChangesAsync(ct);
            await apps.SetProtocolKeyAsync(applicationId, new SetProtocolKeyRequestContracts(client.Protocol, clientId), ct);
        }
        catch
        {
            await store.DeleteAsync(storeId, CancellationToken.None); // compensate: no orphaned protocol client
            throw;
        }
        audit.Enqueue(new AuditEntryAuditing("admin.app.oauth_registered") { TargetType = "application", TargetId = applicationId.ToString(), Data = new { clientId, kind = input.Kind.ToString() } });
        await db.SaveChangesAsync(ct);
        return new OAuthClientRegisteredContracts(clientId, secret);
    }

    public async Task<OAuthSettingsViewContracts> GetAsync(Guid applicationId, CancellationToken ct)
    {
        var client = await LoadAsync(applicationId, ct);
        var view = await store.GetAsync(client.OpenIddictApplicationId, client.ClientId, client.Kind, ct);
        return view with
        {
            Resources = client.Resources, TokenExchange = client.TokenExchange, TokenExchangeMode = client.TokenExchangeMode, ServedResources = client.ServedResources,
            Ciba = client.Ciba, CibaDeliveryMode = client.CibaDeliveryMode, CibaNotificationEndpoint = client.CibaNotificationEndpoint, CibaUserCode = client.CibaUserCode,
        };
    }

    public async Task UpdateAsync(Guid applicationId, OAuthSettingsInputContracts input, CancellationToken ct)
    {
        var client = await LoadAsync(applicationId, ct);
        RedirectUriPolicy.Validate(client.Kind, input.RedirectUris, input.PostLogoutRedirectUris);
        AuthorizationScopePolicy.Validate(input.AuthorizationScopes);
        var app = await apps.GetAsync(applicationId, ct) ?? throw new NotFoundExceptionDomain("Application");
        if (input.Resources is not null) client.Resources = await resources.ValidateGrantsAsync(input.Resources, ct);
        if (input.ServedResources is not null) client.ServedResources = await resources.ValidateGrantsAsync(input.ServedResources, ct);
        if (input.TokenExchangeMode is { } mode)
            client.TokenExchangeMode = TokenExchangePolicy.IsMode(mode) ? mode
                : throw new DomainValidationExceptionDomain("The token exchange mode is 'delegation' or 'impersonation'.");
        if (input.TokenExchange is { } exchange)
        {
            if (exchange && !client.IsConfidential)
                throw new DomainValidationExceptionDomain("Only confidential clients (web back ends, machines) can exchange tokens.");
            client.TokenExchange = exchange;
        }
        if (input.Ciba is { } backchannel)
        {
            if (backchannel && !client.IsConfidential)
                throw new DomainValidationExceptionDomain("Only confidential clients (web back ends, machines) can use backchannel authentication (CIBA).");
            client.Ciba = backchannel;
        }
        if (input.CibaDeliveryMode is { } delivery)
            client.CibaDeliveryMode = CibaRules.IsMode(delivery) ? delivery : throw new DomainValidationExceptionDomain("The CIBA delivery mode is 'poll' or 'ping'.");
        if (input.CibaNotificationEndpoint is not null)
            client.CibaNotificationEndpoint = string.IsNullOrWhiteSpace(input.CibaNotificationEndpoint) ? null : input.CibaNotificationEndpoint.Trim();
        if (input.CibaUserCode is { } userCode) client.CibaUserCode = userCode;
        if (client.Ciba && client.CibaDeliveryMode == CibaRules.ModePing
            && !CibaRules.IsValidNotificationEndpoint(client.CibaNotificationEndpoint, cibaOptions.Value.AllowHttpLoopbackNotifications))
            throw new DomainValidationExceptionDomain("Ping delivery needs an https notification endpoint.");
        await db.SaveChangesAsync(ct);
        // The OpenIddict permissions are rebuilt from the settings: pass the stored token-exchange choice when the input leaves it unchanged.
        await store.UpdateAsync(client.OpenIddictApplicationId, app.DisplayName, client.Kind, input with { TokenExchange = client.TokenExchange, Ciba = client.Ciba }, ct);
        // Updating rewrites the client's permissions: put its API resources (RFC 8707) back.
        var tenant = tenantContext.Require();
        await resources.SyncClientAsync(client, await resources.CatalogAsync(tenant.Id, tenant.Slug, ct), ct);
        await audit.RecordAsync(new AuditEntryAuditing("admin.app.oauth_updated")
        {
            TargetType = "application", TargetId = applicationId.ToString(),
            Data = new
            {
                input.RedirectUris, input.PostLogoutRedirectUris, input.AllowRefreshTokens, input.AuthorizationScopes, resources = client.Resources,
                tokenExchange = client.TokenExchange, tokenExchangeMode = client.TokenExchangeMode, servedResources = client.ServedResources,
                ciba = client.Ciba, cibaDeliveryMode = client.CibaDeliveryMode, cibaNotificationEndpoint = client.CibaNotificationEndpoint, cibaUserCode = client.CibaUserCode,
            },
        }, ct);
    }

    public async Task<string> RotateSecretAsync(Guid applicationId, CancellationToken ct)
    {
        var client = await LoadAsync(applicationId, ct);
        if (!client.IsConfidential) throw new DomainValidationExceptionDomain("Public clients do not have a secret.");
        var secret = await store.RotateSecretAsync(client.OpenIddictApplicationId, ct);
        await audit.RecordAsync(new AuditEntryAuditing("admin.app.secret_rotated") { TargetType = "application", TargetId = applicationId.ToString() }, ct);
        return secret;
    }

    public async Task DeleteForApplicationAsync(Guid applicationId, CancellationToken ct)
    {
        var client = await db.Clients.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.ApplicationId == applicationId, ct);
        if (client is null) return;
        await store.DeleteAsync(client.OpenIddictApplicationId, ct);
        db.Clients.Remove(client);
        await db.SaveChangesAsync(ct);
    }

    private async Task<OAuthClient> LoadAsync(Guid applicationId, CancellationToken ct) =>
        await db.Clients.FirstOrDefaultAsync(c => c.ApplicationId == applicationId, ct) ?? throw new NotFoundExceptionDomain("OAuth registration");
}
