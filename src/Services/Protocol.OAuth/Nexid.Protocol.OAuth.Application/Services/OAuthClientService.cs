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
    IAuditPublisherAuditing audit)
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
        return await store.GetAsync(client.OpenIddictApplicationId, client.ClientId, client.Kind, ct);
    }

    public async Task UpdateAsync(Guid applicationId, OAuthSettingsInputContracts input, CancellationToken ct)
    {
        var client = await LoadAsync(applicationId, ct);
        RedirectUriPolicy.Validate(client.Kind, input.RedirectUris, input.PostLogoutRedirectUris);
        AuthorizationScopePolicy.Validate(input.AuthorizationScopes);
        var app = await apps.GetAsync(applicationId, ct) ?? throw new NotFoundExceptionDomain("Application");
        await store.UpdateAsync(client.OpenIddictApplicationId, app.DisplayName, client.Kind, input, ct);
        await audit.RecordAsync(new AuditEntryAuditing("admin.app.oauth_updated")
        {
            TargetType = "application", TargetId = applicationId.ToString(), Data = new { input.RedirectUris, input.PostLogoutRedirectUris, input.AllowRefreshTokens, input.AuthorizationScopes },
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
