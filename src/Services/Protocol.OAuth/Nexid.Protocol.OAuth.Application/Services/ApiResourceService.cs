using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.Auditing;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Common.SharedKernel;
using Nexid.Protocol.OAuth.Application.Abstractions;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Options;
using Nexid.Protocol.OAuth.Domain;

namespace Nexid.Protocol.OAuth.Application.Services;

/// <summary>
/// API resources (RFC 8707) of an organisation: the ones its administrators define plus the installation's
/// (<c>Nexid:OAuth:Resources</c>, read-only). Whenever a resource or a client's grant changes, the affected clients'
/// OpenIddict applications are rewritten with their permitted resources, which is what the authorization and token
/// endpoints check.
/// </summary>
public sealed class ApiResourceService(IOAuthDbContextAbstractions db, IClientRegistrationStoreAbstractions store, IOptions<ResourceCatalogOptions> options,
    IOptions<NexidOptions> nexid, ITenantContextTenancy tenantContext, ITenantDirectoryTenancy tenants, IAuditPublisherAuditing audit)
{
    public const string SourceAdmin = "admin";
    public const string SourceConfiguration = "configuration";
    public const string SourceNexid = "nexid";

    /// <summary>One resource as the token endpoints and the metadata documents see it.</summary>
    public sealed record Entry(Guid? Id, string Identifier, string Name, string? Description, IReadOnlyList<string> Scopes, bool Enabled, string Source,
        string? DocumentationUrl = null, string? PolicyUrl = null, string? TermsUrl = null, bool DynamicClients = false);

    /// <summary>The public origin of this installation, without trailing slash.</summary>
    public string Origin => nexid.Value.PublicOriginUri.ToString().TrimEnd('/');

    /// <summary>The issuer exactly as the discovery document states it (with its trailing slash), for exact comparison (RFC 8414 §3.3).</summary>
    public string Issuer => nexid.Value.PublicOriginUri.AbsoluteUri;

    /// <summary>
    /// Where Nexid publishes a resource's RFC 9728 document: Nexid's own APIs at the standard well-known location of
    /// their identifier (they live on this origin); others as a hosted copy the API can point clients to.
    /// </summary>
    public string MetadataUrl(Entry entry, string tenantSlug) => entry.Source == SourceNexid
        ? Origin + "/.well-known/oauth-protected-resource" + new Uri(entry.Identifier).AbsolutePath
        : $"{Origin}/api/oauth/protected-resources/{Uri.EscapeDataString(tenantSlug)}?resource={Uri.EscapeDataString(entry.Identifier)}";

    public async Task<IReadOnlyList<ApiResourceViewContracts>> ListAsync(CancellationToken ct)
    {
        var tenant = tenantContext.Require();
        var catalog = await CatalogAsync(tenant.Id, tenant.Slug, ct);
        var grants = await db.Clients.AsNoTracking().Select(c => c.Resources).ToListAsync(ct);
        return catalog.Values
            .OrderBy(e => e.Source switch { SourceNexid => 0, SourceConfiguration => 1, _ => 2 }).ThenBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(e => new ApiResourceViewContracts(e.Id, e.Identifier, e.Name, e.Description, e.Scopes, e.Enabled, e.Source,
                grants.Count(g => g.Contains(e.Identifier)), e.DocumentationUrl, e.PolicyUrl, e.TermsUrl, MetadataUrl(e, tenant.Slug), e.DynamicClients))
            .ToList();
    }

    public async Task<ApiResourceViewContracts> CreateAsync(ApiResourceInputContracts input, CancellationToken ct)
    {
        var tenant = tenantContext.Require();
        var (identifier, scopes) = ApiResourcePolicy.Validate(input.Identifier, input.Name, input.Scopes);
        var catalog = await CatalogAsync(tenant.Id, tenant.Slug, ct);
        if (catalog.ContainsKey(identifier)) throw new ConflictExceptionDomain($"An API resource '{identifier}' already exists.");

        var resource = new ApiResource
        {
            TenantId = tenant.Id, Identifier = identifier, Name = input.Name.Trim(), Description = Clean(input.Description), Scopes = scopes, Enabled = input.Enabled,
            DocumentationUrl = ApiResourcePolicy.Url(input.DocumentationUrl, "documentation URL"),
            PolicyUrl = ApiResourcePolicy.Url(input.PolicyUrl, "policy URL"),
            TermsUrl = ApiResourcePolicy.Url(input.TermsUrl, "terms of service URL"),
            DynamicClients = input.DynamicClients,
        };
        db.ApiResources.Add(resource);
        await store.EnsureScopesAsync(scopes, ct);
        await db.SaveChangesAsync(ct);
        await audit.RecordAsync(new AuditEntryAuditing("admin.api_resource.created")
        {
            TargetType = "api_resource", TargetId = resource.Id.ToString(), Data = new { identifier, scopes },
        }, ct);
        return View(resource, 0, tenant.Slug);
    }

    public async Task<ApiResourceViewContracts> UpdateAsync(Guid id, ApiResourceInputContracts input, CancellationToken ct)
    {
        var resource = await db.ApiResources.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundExceptionDomain("API resource");
        var (identifier, scopes) = ApiResourcePolicy.Validate(input.Identifier, input.Name, input.Scopes);
        // The identifier is what clients and tokens carry: changing it would break them silently. Create a new resource instead.
        if (!string.Equals(identifier, resource.Identifier, StringComparison.Ordinal))
            throw new DomainValidationExceptionDomain("The identifier of an API resource cannot change. Add a new resource and move the applications to it.");

        resource.Name = input.Name.Trim();
        resource.Description = Clean(input.Description);
        resource.Scopes = scopes;
        resource.Enabled = input.Enabled;
        resource.DocumentationUrl = ApiResourcePolicy.Url(input.DocumentationUrl, "documentation URL");
        resource.PolicyUrl = ApiResourcePolicy.Url(input.PolicyUrl, "policy URL");
        resource.TermsUrl = ApiResourcePolicy.Url(input.TermsUrl, "terms of service URL");
        resource.DynamicClients = input.DynamicClients;
        resource.UpdatedAt = DateTimeOffset.UtcNow;
        await store.EnsureScopesAsync(scopes, ct);
        await db.SaveChangesAsync(ct);
        await SyncTenantAsync(ct);
        await audit.RecordAsync(new AuditEntryAuditing("admin.api_resource.updated")
        {
            TargetType = "api_resource", TargetId = resource.Id.ToString(), Data = new { identifier, scopes, input.Enabled },
        }, ct);
        var grants = await db.Clients.AsNoTracking().Select(c => c.Resources).ToListAsync(ct);
        return View(resource, grants.Count(g => g.Contains(identifier)), tenantContext.Require().Slug);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var resource = await db.ApiResources.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundExceptionDomain("API resource");
        foreach (var client in await db.Clients.ToListAsync(ct))
            if (client.Resources.Remove(resource.Identifier)) client.Resources = [.. client.Resources];
        db.ApiResources.Remove(resource);
        await db.SaveChangesAsync(ct);
        await SyncTenantAsync(ct);
        await audit.RecordAsync(new AuditEntryAuditing("admin.api_resource.deleted")
        {
            TargetType = "api_resource", TargetId = id.ToString(), Data = new { resource.Identifier },
        }, ct);
    }

    /// <summary>Checks a client's requested grants against the organisation's resources; returns them canonical.</summary>
    public async Task<List<string>> ValidateGrantsAsync(IEnumerable<string> identifiers, CancellationToken ct)
    {
        var tenant = tenantContext.Require();
        var catalog = await CatalogAsync(tenant.Id, tenant.Slug, ct);
        var result = new List<string>();
        foreach (var raw in identifiers)
        {
            var identifier = ResourceIndicatorDomain.Normalize(raw) ?? throw new DomainValidationExceptionDomain($"'{raw}' is not a valid API resource identifier.");
            if (!catalog.ContainsKey(identifier)) throw new DomainValidationExceptionDomain($"There is no API resource '{identifier}'. Add it under API resources first.");
            if (!result.Contains(identifier)) result.Add(identifier);
        }
        return result;
    }

    /// <summary>Rewrites one client's permitted resources (enabled ones only) into its OpenIddict application.</summary>
    public async Task SyncClientAsync(OAuthClient client, IReadOnlyDictionary<string, Entry> catalog, CancellationToken ct)
    {
        // Self-registered clients get exactly the APIs opened to them; others, what an administrator granted.
        var granted = SelfRegistrationRules.IsSelfRegistered(client.Source)
            ? catalog.Values.Where(e => e.Enabled && e.DynamicClients).ToList()
            : client.Resources.Where(r => catalog.TryGetValue(r, out var e) && e.Enabled).Select(r => catalog[r]).ToList();
        await store.SetResourcesAsync(client.OpenIddictApplicationId,
            granted.ToDictionary(e => e.Identifier, e => e.Scopes, StringComparer.Ordinal),
            granted.ToDictionary(e => e.Identifier, e => e.Name, StringComparer.Ordinal), ct);
    }

    /// <summary>Every client of the current organisation that has, or had, resource grants.</summary>
    public async Task SyncTenantAsync(CancellationToken ct)
    {
        var tenant = tenantContext.Require();
        var catalog = await CatalogAsync(tenant.Id, tenant.Slug, ct);
        foreach (var client in await db.Clients.AsNoTracking().ToListAsync(ct))
            await SyncClientAsync(client, catalog, ct);
    }

    /// <summary>
    /// Start-up: every client with grants, in every organisation, so changes to <c>Nexid:OAuth:Resources</c> reach them.
    /// Runs without an ambient organisation.
    /// </summary>
    public async Task<int> SyncAllAsync(CancellationToken ct)
    {
        var configured = options.Value.Resources.SelectMany(r => r.Scopes).Where(ResourceIndicatorDomain.IsValidScope).Distinct(StringComparer.Ordinal).ToList();
        if (configured.Count > 0) await store.EnsureScopesAsync(configured, ct);

        // Filtered in memory: list columns are JSON text on databases without native collections.
        var clients = (await db.Clients.IgnoreQueryFilters().AsNoTracking().ToListAsync(ct)).Where(c => c.Resources.Count > 0).ToList();
        foreach (var group in clients.GroupBy(c => c.TenantId))
        {
            var tenant = await tenants.GetByIdAsync(group.Key, ct);
            if (tenant is null) continue;
            var catalog = await CatalogAsync(tenant.Id, tenant.Slug, ct, ignoreFilters: true);
            foreach (var client in group) await SyncClientAsync(client, catalog, ct);
        }
        return clients.Count;
    }

    /// <summary>
    /// The organisation's resources by identifier: its own, then the installation's, then Nexid's own APIs (later ones
    /// win on a clash, so an organisation cannot redefine a shared or built-in identifier).
    /// </summary>
    public async Task<IReadOnlyDictionary<string, Entry>> CatalogAsync(Guid tenantId, string tenantSlug, CancellationToken ct, bool ignoreFilters = false)
    {
        var query = ignoreFilters ? db.ApiResources.IgnoreQueryFilters().Where(r => r.TenantId == tenantId) : db.ApiResources.AsQueryable();
        var catalog = new Dictionary<string, Entry>(StringComparer.Ordinal);
        foreach (var r in await query.AsNoTracking().ToListAsync(ct))
            catalog[r.Identifier] = new Entry(r.Id, r.Identifier, r.Name, r.Description, r.Scopes, r.Enabled, SourceAdmin, r.DocumentationUrl, r.PolicyUrl, r.TermsUrl,
                r.DynamicClients);
        foreach (var seed in options.Value.Resources)
        {
            if (seed.Tenants.Count > 0 && !seed.Tenants.Contains(tenantSlug, StringComparer.OrdinalIgnoreCase)) continue;
            if (ResourceIndicatorDomain.Normalize(seed.Identifier) is not { } identifier) continue;
            var scopes = seed.Scopes.Where(s => ResourceIndicatorDomain.IsValidScope(s) && !ApiResourcePolicy.IsReserved(s)).Distinct(StringComparer.Ordinal).ToList();
            catalog[identifier] = new Entry(null, identifier, string.IsNullOrWhiteSpace(seed.Name) ? identifier : seed.Name, seed.Description, scopes, true,
                SourceConfiguration, SafeUrl(seed.DocumentationUrl), SafeUrl(seed.PolicyUrl), SafeUrl(seed.TermsUrl), seed.DynamicClients);
        }
        foreach (var api in NexidApiResource.All)
        {
            if (ResourceIndicatorDomain.Normalize(api.IdentifierAt(Origin)) is not { } identifier) continue;
            catalog[identifier] = new Entry(null, identifier, api.Name, api.Description, api.Scopes, true, SourceNexid);
        }
        return catalog;
    }

    private ApiResourceViewContracts View(ApiResource r, int applications, string tenantSlug) =>
        new(r.Id, r.Identifier, r.Name, r.Description, r.Scopes, r.Enabled, SourceAdmin, applications, r.DocumentationUrl, r.PolicyUrl, r.TermsUrl,
            MetadataUrl(new Entry(r.Id, r.Identifier, r.Name, r.Description, r.Scopes, r.Enabled, SourceAdmin), tenantSlug), r.DynamicClients);

    private static string? SafeUrl(string? value)
    {
        try
        {
            return ApiResourcePolicy.Url(value, "URL");
        }
        catch (DomainValidationExceptionDomain)
        {
            return null; // a malformed configured URL is left out of the metadata rather than stopping the service
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim()[..Math.Min(value.Trim().Length, 1000)];
}
