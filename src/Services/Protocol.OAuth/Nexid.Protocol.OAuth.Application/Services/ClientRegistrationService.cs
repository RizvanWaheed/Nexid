using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Common.SharedKernel;
using Nexid.Protocol.OAuth.Application.Abstractions;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Options;
using Nexid.Protocol.OAuth.Domain;

namespace Nexid.Protocol.OAuth.Application.Services;

/// <summary>
/// Clients that register themselves: OAuth 2.0 Dynamic Client Registration (RFC 7591), its management protocol
/// (RFC 7592), and clients identified by a client ID metadata document (CIMD, the way MCP clients identify themselves).
/// <para>
/// Each organisation chooses a mode (off, initial access token, open) and whether metadata documents are accepted.
/// Self-registered clients are public clients with PKCE, always shown the consent screen, limited to the API resources
/// opened to them and to https or loopback redirect URIs, and deleted after a period without use.
/// </para>
/// <para>
/// Their organisation is, in this order: the one the request names (<c>?tenant=</c>, an organisation hostname), the one
/// of the initial access token, then <c>Nexid:OAuth:Registration:DefaultTenant</c>.
/// </para>
/// </summary>
public sealed class ClientRegistrationService(IOAuthDbContextAbstractions db, IClientRegistrationStoreAbstractions store, IAppRegistryClientClientContracts apps,
    ApiResourceService resources, OAuthClientService clients, ITenantContextTenancy tenantContext, ITenantDirectoryTenancy tenants,
    IClientMetadataFetcherAbstractions fetcher, IOptions<ClientRegistrationOptions> options, IMemoryCache cache, IAuditPublisherAuditing audit, TimeProvider time)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // ── Policy ───────────────────────────────────────────────────────────────────────────────────────────────────────────

    public async Task<RegistrationPolicyViewContracts> GetPolicyAsync(CancellationToken ct)
    {
        var tenant = tenantContext.Require();
        var policy = await PolicyAsync(tenant.Id, ct);
        return View(policy, tenant.Slug);
    }

    public async Task<RegistrationPolicyViewContracts> UpdatePolicyAsync(RegistrationPolicyInputContracts input, CancellationToken ct)
    {
        var tenant = tenantContext.Require();
        if (!RegistrationPolicy.IsMode(input.Mode)) throw new DomainValidationExceptionDomain("The mode is 'off', 'token' or 'open'.");
        if (input.UnusedClientDays is < 1 or > 3650) throw new DomainValidationExceptionDomain("Unused clients are kept between 1 and 3650 days.");
        var domains = (input.TrustedClientDomains ?? []).Select(d => d.Trim().TrimStart('.').ToLowerInvariant()).Where(d => d.Length > 0).Distinct().ToList();
        if (domains.FirstOrDefault(d => Uri.CheckHostName(d) != UriHostNameType.Dns) is { } bad) throw new DomainValidationExceptionDomain($"'{bad}' is not a host name.");

        var policy = await db.RegistrationPolicies.FirstOrDefaultAsync(ct);
        if (policy is null) db.RegistrationPolicies.Add(policy = new RegistrationPolicy { TenantId = tenant.Id });
        policy.Mode = input.Mode;
        policy.ClientMetadataDocuments = input.ClientMetadataDocuments;
        policy.TrustedClientDomains = domains;
        policy.UnusedClientDays = input.UnusedClientDays;
        policy.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await audit.RecordAsync(new AuditEntryAuditing("admin.oauth.registration_policy_updated")
        {
            TargetType = "tenant", TargetId = tenant.Id.ToString(), Data = new { input.Mode, input.ClientMetadataDocuments, domains, input.UnusedClientDays },
        }, ct);
        return View(policy, tenant.Slug);
    }

    private async Task<RegistrationPolicy> PolicyAsync(Guid tenantId, CancellationToken ct) =>
        await db.RegistrationPolicies.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(p => p.TenantId == tenantId, ct) ?? new RegistrationPolicy { TenantId = tenantId };

    private RegistrationPolicyViewContracts View(RegistrationPolicy p, string slug) =>
        new(p.Mode, p.ClientMetadataDocuments, p.TrustedClientDomains, p.UnusedClientDays, options.Value.Enabled, options.Value.ClientMetadataDocuments,
            string.Equals(options.Value.DefaultTenant, slug, StringComparison.OrdinalIgnoreCase), resources.Origin + "/connect/register");

    // ── Initial access tokens ────────────────────────────────────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<InitialAccessTokenViewContracts>> ListTokensAsync(CancellationToken ct)
    {
        var now = time.GetUtcNow();
        return (await db.InitialAccessTokens.AsNoTracking().OrderByDescending(t => t.CreatedAt).ToListAsync(ct)).Select(t => View(t, now)).ToList();
    }

    public async Task<InitialAccessTokenCreatedContracts> CreateTokenAsync(InitialAccessTokenInputContracts input, CancellationToken ct)
    {
        var tenant = tenantContext.Require();
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Trim().Length > 200) throw new DomainValidationExceptionDomain("Give the token a name of up to 200 characters.");
        if (input.ExpiresInDays is < 1 or > 3650) throw new DomainValidationExceptionDomain("A token expires after 1 to 3650 days, or never.");
        if (input.MaxUses is < 1) throw new DomainValidationExceptionDomain("Allow at least one registration, or leave the limit empty.");
        var value = "nxr_" + SecretGeneratorSecurity.Generate(32);
        var token = new InitialAccessToken
        {
            TenantId = tenant.Id, Name = input.Name.Trim(), TokenHash = Hash(value), MaxUses = input.MaxUses,
            ExpiresAt = input.ExpiresInDays is { } days ? time.GetUtcNow().AddDays(days) : null,
        };
        db.InitialAccessTokens.Add(token);
        await db.SaveChangesAsync(ct);
        await audit.RecordAsync(new AuditEntryAuditing("admin.oauth.initial_access_token_created")
        {
            TargetType = "initial_access_token", TargetId = token.Id.ToString(), Data = new { token.Name, token.ExpiresAt, token.MaxUses },
        }, ct);
        return new InitialAccessTokenCreatedContracts(View(token, time.GetUtcNow()), value);
    }

    public async Task RevokeTokenAsync(Guid id, CancellationToken ct)
    {
        var token = await db.InitialAccessTokens.FirstOrDefaultAsync(t => t.Id == id, ct) ?? throw new NotFoundExceptionDomain("Initial access token");
        token.RevokedAt ??= time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await audit.RecordAsync(new AuditEntryAuditing("admin.oauth.initial_access_token_revoked") { TargetType = "initial_access_token", TargetId = id.ToString() }, ct);
    }

    private static InitialAccessTokenViewContracts View(InitialAccessToken t, DateTimeOffset now) =>
        new(t.Id, t.Name, t.CreatedAt, t.ExpiresAt, t.MaxUses, t.Uses, t.RevokedAt, t.IsUsable(now));

    // ── Self-registered clients (admin view) ─────────────────────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<SelfRegisteredClientViewContracts>> ListClientsAsync(CancellationToken ct)
    {
        var tenant = tenantContext.Require();
        var policy = await PolicyAsync(tenant.Id, ct);
        var list = await db.Clients.AsNoTracking().ToListAsync(ct);
        return list.Where(c => SelfRegistrationRules.IsSelfRegistered(c.Source)).OrderByDescending(c => c.LastUsedAt ?? c.CreatedAt).Select(c =>
        {
            var metadata = Parse(c.Metadata);
            return new SelfRegisteredClientViewContracts(c.ApplicationId, c.ClientId, metadata?.ClientName, c.Source, metadata?.RedirectUris ?? [], metadata?.SoftwareId,
                c.CreatedAt, c.LastUsedAt, (c.LastUsedAt ?? c.CreatedAt).AddDays(policy.UnusedClientDays));
        }).ToList();
    }

    public async Task DeleteClientAsync(Guid applicationId, CancellationToken ct)
    {
        var client = await db.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.ApplicationId == applicationId, ct) ?? throw new NotFoundExceptionDomain("Client");
        if (!SelfRegistrationRules.IsSelfRegistered(client.Source)) throw new ConflictExceptionDomain("Only self-registered clients are removed here; delete other applications under Applications.");
        await RemoveAsync(client, "admin", ct);
    }

    // ── RFC 7591: registration ───────────────────────────────────────────────────────────────────────────────────────────

    public async Task<RegistrationResultContracts> RegisterAsync(ClientRegistrationRequestContracts request, string? bearer, string? ip, CancellationToken ct)
    {
        var settings = options.Value;
        if (!settings.Enabled) return RegistrationResultContracts.Error(404, "invalid_request", "Client registration is not available on this server.");

        var now = time.GetUtcNow();
        InitialAccessToken? initial = null;
        if (!string.IsNullOrEmpty(bearer))
        {
            var hash = Hash(bearer);
            initial = await db.InitialAccessTokens.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
            if (initial is null || !initial.IsUsable(now))
                return RegistrationResultContracts.Error(401, "invalid_token", "The initial access token is not valid.", "Bearer error=\"invalid_token\"");
        }

        var tenant = await ResolveTenantAsync(initial?.TenantId, ct);
        if (tenant is null)
            return RegistrationResultContracts.Error(400, "invalid_client_metadata",
                "The organisation is unknown: register at the organisation's address (?tenant=) or with an initial access token.");
        if (initial is not null && initial.TenantId != tenant.Id)
            return RegistrationResultContracts.Error(401, "invalid_token", "The initial access token belongs to another organisation.", "Bearer error=\"invalid_token\"");

        var policy = await PolicyAsync(tenant.Id, ct);
        if (policy.Mode == RegistrationPolicy.ModeOff)
            return RegistrationResultContracts.Error(403, "access_denied", "This organisation does not accept client registrations.");
        if (policy.Mode == RegistrationPolicy.ModeToken && initial is null)
            return RegistrationResultContracts.Error(401, "invalid_token", "This organisation requires an initial access token to register clients.", "Bearer");
        if (initial is null && !WithinRateLimit(ip, settings.MaxRegistrationsPerHour))
            return RegistrationResultContracts.Error(429, "too_many_requests", "Too many registrations from this address; try again later.");

        if (SelfRegistrationRules.Validate(request.RedirectUris, request.GrantTypes, request.ResponseTypes, request.TokenEndpointAuthMethod) is { } invalid)
            return RegistrationResultContracts.Error(400, invalid.Error, invalid.Description);

        var registrationToken = "nxm_" + SecretGeneratorSecurity.Generate(32);
        var client = await CreateClientAsync(tenant, $"dyn_{SecretGeneratorSecurity.Generate(18).Replace("-", "x").Replace("_", "y")}", request,
            SelfRegistrationRules.SourceDynamic, Hash(registrationToken), ct);
        if (initial is not null)
        {
            var tracked = await db.InitialAccessTokens.IgnoreQueryFilters().FirstAsync(t => t.Id == initial.Id, ct);
            tracked.Uses++;
            await db.SaveChangesAsync(ct);
        }
        await audit.RecordAsync(new AuditEntryAuditing("oauth.client.registered")
        {
            TenantId = tenant.Id, ActorType = initial is null ? "anonymous" : "initial_access_token", ActorId = initial?.Id.ToString() ?? ip,
            TargetType = "application", TargetId = client.ApplicationId.ToString(),
            Data = new { client.ClientId, request.ClientName, request.RedirectUris, request.SoftwareId, request.SoftwareVersion, ip },
        }, ct);
        return new RegistrationResultContracts(201, await InformationAsync(client, registrationToken, ct));
    }

    // ── RFC 7592: client configuration endpoint ──────────────────────────────────────────────────────────────────────────

    public async Task<RegistrationResultContracts> ReadAsync(string clientId, string? bearer, CancellationToken ct)
    {
        if (await AuthorizedAsync(clientId, bearer, ct) is not { } client) return Unauthorized();
        return new RegistrationResultContracts(200, await InformationAsync(client, null, ct));
    }

    public async Task<RegistrationResultContracts> UpdateAsync(string clientId, string? bearer, ClientRegistrationRequestContracts request, CancellationToken ct)
    {
        if (await AuthorizedAsync(clientId, bearer, ct) is not { } client) return Unauthorized();
        if (request.ClientId is { } named && named != clientId) return RegistrationResultContracts.Error(400, "invalid_client_metadata", "client_id cannot change.");
        if (SelfRegistrationRules.Validate(request.RedirectUris, request.GrantTypes, request.ResponseTypes, request.TokenEndpointAuthMethod) is { } invalid)
            return RegistrationResultContracts.Error(400, invalid.Error, invalid.Description);

        await ApplyMetadataAsync(client, request, ct);
        await audit.RecordAsync(new AuditEntryAuditing("oauth.client.updated")
        {
            TenantId = client.TenantId, ActorType = "client", ActorId = clientId, TargetType = "application", TargetId = client.ApplicationId.ToString(),
            Data = new { request.ClientName, request.RedirectUris },
        }, ct);
        return new RegistrationResultContracts(200, await InformationAsync(client, null, ct));
    }

    public async Task<RegistrationResultContracts> DeleteAsync(string clientId, string? bearer, CancellationToken ct)
    {
        if (await AuthorizedAsync(clientId, bearer, ct) is not { } client) return Unauthorized();
        await RemoveAsync(client, "client", ct);
        return new RegistrationResultContracts(204, null);
    }

    private async Task<OAuthClient?> AuthorizedAsync(string clientId, string? bearer, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(bearer)) return null;
        var client = await db.Clients.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.ClientId == clientId, ct);
        if (client is not { Source: SelfRegistrationRules.SourceDynamic, RegistrationTokenHash: { } expected }) return null;
        if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(expected), Encoding.ASCII.GetBytes(Hash(bearer)))) return null;
        if (await tenants.GetByIdAsync(client.TenantId, ct) is not { Status: TenantStatusDomain.Active } tenant) return null;
        tenantContext.Set(tenant);
        return client;
    }

    private static RegistrationResultContracts Unauthorized() =>
        RegistrationResultContracts.Error(401, "invalid_token", "The registration access token is not valid for this client.", "Bearer error=\"invalid_token\"");

    // ── Client ID metadata documents ─────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Called when an authorization request names an https URL as client_id: registers the client from its metadata
    /// document on first use, refreshes it when the copy is older than <c>MetadataDocumentRefresh</c>.
    /// </summary>
    public async Task<MetadataDocumentResultContracts> EnsureMetadataDocumentClientAsync(MetadataDocumentClientContracts request, CancellationToken ct)
    {
        var settings = options.Value;
        if (!settings.Enabled || !settings.ClientMetadataDocuments)
            return new MetadataDocumentResultContracts(false, "invalid_client", "Client ID metadata documents are not accepted on this server.");
        if (request.ClientId.Length > 100)
            return new MetadataDocumentResultContracts(false, "invalid_client", "The client ID metadata document URL is too long (100 characters at most).");

        var existing = await db.Clients.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.ClientId == request.ClientId, ct);
        if (existing is not null)
        {
            if (existing.Source != SelfRegistrationRules.SourceMetadataDocument) return new MetadataDocumentResultContracts(true); // an ordinary client of that name
            if (request.TenantId is { } asked && asked != existing.TenantId)
                return new MetadataDocumentResultContracts(false, "invalid_client", "This client is registered with another organisation on this server.");
            var owner = await tenants.GetByIdAsync(existing.TenantId, ct);
            if (owner is not { Status: TenantStatusDomain.Active }) return new MetadataDocumentResultContracts(false, "invalid_client", "The client's organisation is not active.");
            tenantContext.Set(owner);
            if (existing.MetadataFetchedAt is { } fetched && time.GetUtcNow() - fetched < settings.MetadataDocumentRefresh) return new MetadataDocumentResultContracts(true);
            var (refreshed, refreshError) = await FetchDocumentAsync(request.ClientId, (await PolicyAsync(owner.Id, ct)).TrustedClientDomains, ct);
            if (refreshed is null) return new MetadataDocumentResultContracts(false, "invalid_client", refreshError);
            await ApplyMetadataAsync(existing, refreshed, ct);
            return new MetadataDocumentResultContracts(true);
        }

        var tenant = await ResolveTenantAsync(request.TenantId, ct);
        if (tenant is null) return new MetadataDocumentResultContracts(false, "invalid_client", "The organisation is unknown: sign in at the organisation's address (?tenant=).");
        var policy = await PolicyAsync(tenant.Id, ct);
        if (!policy.ClientMetadataDocuments || policy.Mode == RegistrationPolicy.ModeOff)
            return new MetadataDocumentResultContracts(false, "invalid_client", "This organisation does not accept clients identified by metadata documents.");
        if (!SelfRegistrationRules.IsMetadataDocumentUrl(request.ClientId, policy.TrustedClientDomains))
            return new MetadataDocumentResultContracts(false, "invalid_client", "The client_id is not an accepted metadata document URL.");

        var (document, error) = await FetchDocumentAsync(request.ClientId, policy.TrustedClientDomains, ct);
        if (document is null) return new MetadataDocumentResultContracts(false, "invalid_client", error);
        var client = await CreateClientAsync(tenant, request.ClientId, document, SelfRegistrationRules.SourceMetadataDocument, null, ct);
        await audit.RecordAsync(new AuditEntryAuditing("oauth.client.registered")
        {
            TenantId = tenant.Id, ActorType = "metadata_document", ActorId = request.ClientId, TargetType = "application", TargetId = client.ApplicationId.ToString(),
            Data = new { client.ClientId, document.ClientName, document.RedirectUris, document.SoftwareId },
        }, ct);
        return new MetadataDocumentResultContracts(true);
    }

    private async Task<(ClientRegistrationRequestContracts? Document, string? Error)> FetchDocumentAsync(string url, IReadOnlyCollection<string> trusted, CancellationToken ct)
    {
        if (!SelfRegistrationRules.IsMetadataDocumentUrl(url, trusted)) return (null, "The client_id is not an accepted metadata document URL.");
        string json;
        try
        {
            json = await fetcher.FetchAsync(new Uri(url), ct);
        }
        catch (InvalidOperationException ex)
        {
            return (null, $"The client metadata document could not be used: {ex.Message}");
        }
        ClientRegistrationRequestContracts? document;
        try
        {
            document = JsonSerializer.Deserialize<ClientRegistrationRequestContracts>(json, Json);
        }
        catch (JsonException)
        {
            return (null, "The client metadata document is not valid JSON.");
        }
        if (document is null || document.ClientId != url) return (null, "The client metadata document must state its own URL as client_id.");
        if (SelfRegistrationRules.Validate(document.RedirectUris, document.GrantTypes, document.ResponseTypes, document.TokenEndpointAuthMethod) is { } invalid)
            return (null, invalid.Description);
        return (document, null);
    }

    // ── Shared ───────────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>The organisation: the one already resolved (request, token, CIMD hint), then the installation default.</summary>
    private async Task<TenantInfoTenancy?> ResolveTenantAsync(Guid? hinted, CancellationToken ct)
    {
        TenantInfoTenancy? tenant = tenantContext.Tenant;
        if (tenant is null && hinted is { } id) tenant = await tenants.GetByIdAsync(id, ct);
        if (tenant is null && options.Value.DefaultTenant is { Length: > 0 } slug) tenant = await tenants.GetBySlugAsync(slug, ct);
        if (tenant is not { Status: TenantStatusDomain.Active }) return null;
        tenantContext.Set(tenant);
        return tenant;
    }

    private async Task<OAuthClient> CreateClientAsync(TenantInfoTenancy tenant, string clientId, ClientRegistrationRequestContracts metadata, string source,
        string? registrationTokenHash, CancellationToken ct)
    {
        var name = Name(metadata, clientId);
        var app = await apps.CreateDynamicAppAsync(new CreateDynamicAppRequestContracts(tenant.Id, name, metadata.LogoUri, metadata.PolicyUri, metadata.TosUri,
            source == SelfRegistrationRules.SourceDynamic ? "dynamic" : "cimd"), ct);
        var settings = Settings(metadata);
        var (storeId, _) = await store.CreateAsync(clientId, name, ApplicationKindDomain.Native, settings, ct);
        var client = new OAuthClient
        {
            TenantId = tenant.Id, ApplicationId = app.Id, ClientId = clientId, Kind = ApplicationKindDomain.Native, OpenIddictApplicationId = storeId, Source = source,
            RegistrationTokenHash = registrationTokenHash, Metadata = JsonSerializer.Serialize(metadata, Json),
            MetadataFetchedAt = source == SelfRegistrationRules.SourceMetadataDocument ? time.GetUtcNow() : null,
        };
        db.Clients.Add(client);
        try
        {
            await db.SaveChangesAsync(ct);
            await apps.SetProtocolKeyAsync(app.Id, new SetProtocolKeyRequestContracts(AppProtocolDomain.Oidc, clientId), ct);
            await resources.SyncClientAsync(client, await resources.CatalogAsync(tenant.Id, tenant.Slug, ct), ct);
        }
        catch
        {
            await store.DeleteAsync(storeId, CancellationToken.None);
            await apps.DeleteDynamicAppAsync(app.Id, tenant.Id, CancellationToken.None);
            throw;
        }
        return client;
    }

    private async Task ApplyMetadataAsync(OAuthClient client, ClientRegistrationRequestContracts metadata, CancellationToken ct)
    {
        var name = Name(metadata, client.ClientId);
        await store.UpdateAsync(client.OpenIddictApplicationId, name, client.Kind, Settings(metadata), ct);
        await apps.UpdateDynamicAppAsync(client.ApplicationId, client.TenantId,
            new UpdateDynamicAppRequestContracts(name, metadata.LogoUri, metadata.PolicyUri, metadata.TosUri), ct);
        client.Metadata = JsonSerializer.Serialize(metadata, Json);
        if (client.Source == SelfRegistrationRules.SourceMetadataDocument) client.MetadataFetchedAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        var tenant = tenantContext.Require();
        await resources.SyncClientAsync(client, await resources.CatalogAsync(tenant.Id, tenant.Slug, ct), ct);
    }

    private async Task RemoveAsync(OAuthClient client, string by, CancellationToken ct)
    {
        await apps.DeleteDynamicAppAsync(client.ApplicationId, client.TenantId, ct);
        await clients.DeleteForApplicationAsync(client.ApplicationId, ct); // ApplicationDeleted does it too; this makes it immediate
        await audit.RecordAsync(new AuditEntryAuditing("oauth.client.deleted")
        {
            TenantId = client.TenantId, ActorType = by, TargetType = "application", TargetId = client.ApplicationId.ToString(), Data = new { client.ClientId, client.Source },
        }, ct);
    }

    /// <summary>Deletes self-registered clients unused for longer than their organisation allows (start-up and hourly).</summary>
    public async Task<int> ExpireUnusedAsync(CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var candidates = (await db.Clients.IgnoreQueryFilters().AsNoTracking().ToListAsync(ct)).Where(c => SelfRegistrationRules.IsSelfRegistered(c.Source)).ToList();
        var expired = 0;
        foreach (var group in candidates.GroupBy(c => c.TenantId))
        {
            if (await tenants.GetByIdAsync(group.Key, ct) is not { } tenant) continue;
            tenantContext.Set(tenant);
            var days = (await PolicyAsync(tenant.Id, ct)).UnusedClientDays;
            foreach (var client in group.Where(c => (c.LastUsedAt ?? c.CreatedAt).AddDays(days) < now))
            {
                await RemoveAsync(client, "expiry", ct);
                expired++;
            }
        }
        return expired;
    }

    /// <summary>Records that a self-registered client was used (at most once an hour per client).</summary>
    public async Task TouchAsync(string? clientId, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(clientId) || cache.TryGetValue("nexid:client-used:" + clientId, out _)) return;
        cache.Set("nexid:client-used:" + clientId, true, TimeSpan.FromHours(1));
        var client = await db.Clients.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.ClientId == clientId, ct);
        if (client is null || !SelfRegistrationRules.IsSelfRegistered(client.Source)) return;
        client.LastUsedAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
    }

    private async Task<Dictionary<string, object?>> InformationAsync(OAuthClient client, string? registrationToken, CancellationToken ct)
    {
        var metadata = Parse(client.Metadata) ?? new ClientRegistrationRequestContracts([]);
        var tenant = tenantContext.Require();
        var catalog = await resources.CatalogAsync(tenant.Id, tenant.Slug, ct);
        var resourceScopes = catalog.Values.Where(e => e.Enabled && e.DynamicClients).SelectMany(e => e.Scopes).ToList();
        var refresh = metadata.GrantTypes is not { Count: > 0 } || metadata.GrantTypes.Contains("refresh_token");
        var information = new Dictionary<string, object?>
        {
            ["client_id"] = client.ClientId,
            ["client_id_issued_at"] = client.CreatedAt.ToUnixTimeSeconds(),
            ["client_name"] = Name(metadata, client.ClientId),
            ["redirect_uris"] = metadata.RedirectUris ?? [],
            ["grant_types"] = refresh ? new[] { "authorization_code", "refresh_token" } : new[] { "authorization_code" },
            ["response_types"] = new[] { "code" },
            ["token_endpoint_auth_method"] = "none",
            ["scope"] = string.Join(' ', SelfRegistrationRules.Scopes(metadata.Scope, resourceScopes)),
            ["registration_client_uri"] = $"{resources.Origin}/connect/register/{Uri.EscapeDataString(client.ClientId)}",
        };
        if (registrationToken is not null) information["registration_access_token"] = registrationToken;
        if (metadata.ClientUri is { } uri) information["client_uri"] = uri;
        if (metadata.LogoUri is { } logo) information["logo_uri"] = logo;
        if (metadata.PolicyUri is { } policy) information["policy_uri"] = policy;
        if (metadata.TosUri is { } tos) information["tos_uri"] = tos;
        if (metadata.SoftwareId is { } software) information["software_id"] = software;
        if (metadata.SoftwareVersion is { } version) information["software_version"] = version;
        return information;
    }

    private static OAuthSettingsInputContracts Settings(ClientRegistrationRequestContracts metadata) =>
        new(metadata.RedirectUris ?? [], [], metadata.GrantTypes is not { Count: > 0 } || metadata.GrantTypes.Contains("refresh_token"), false);

    private static string Name(ClientRegistrationRequestContracts metadata, string clientId)
    {
        var name = string.IsNullOrWhiteSpace(metadata.ClientName) ? (Uri.TryCreate(clientId, UriKind.Absolute, out var u) ? u.Host : "Self-registered client") : metadata.ClientName.Trim();
        return name.Length > 120 ? name[..120] : name;
    }

    private static ClientRegistrationRequestContracts? Parse(string? json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            return JsonSerializer.Deserialize<ClientRegistrationRequestContracts>(json, Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private bool WithinRateLimit(string? ip, int perHour)
    {
        var key = "nexid:dcr:" + (ip ?? "unknown");
        var count = cache.GetOrCreate(key, e =>
        {
            e.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
            return new int[1];
        })!;
        return Interlocked.Increment(ref count[0]) <= Math.Max(1, perHour);
    }

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}
