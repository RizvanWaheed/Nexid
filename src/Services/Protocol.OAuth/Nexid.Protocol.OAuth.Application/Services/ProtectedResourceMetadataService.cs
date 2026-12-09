using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.OAuth.Domain;

namespace Nexid.Protocol.OAuth.Application.Services;

/// <summary>
/// RFC 9728 protected-resource metadata documents. Nexid's own APIs are published at the standard well-known location of
/// their identifier (<c>/.well-known/oauth-protected-resource/v1</c>…); an organisation's API resources get a hosted copy
/// (<c>/api/oauth/protected-resources/{organisation}?resource=…</c>) that the API serves itself (the resource-server
/// package can fetch it) or points clients to from its <c>WWW-Authenticate</c> header.
/// </summary>
public sealed class ProtectedResourceMetadataService(ApiResourceService resources, ITenantDirectoryTenancy tenants, ITenantContextTenancy tenantContext)
{
    /// <summary>The document of one of Nexid's own APIs, by the path after <c>/.well-known/oauth-protected-resource</c>.</summary>
    public IReadOnlyDictionary<string, object>? BuiltIn(string? path)
    {
        var normalized = "/" + (path ?? "").Trim('/');
        var api = NexidApiResource.All.FirstOrDefault(a => string.Equals(a.Path, normalized, StringComparison.Ordinal));
        if (api is null || ResourceIndicatorDomain.Normalize(api.IdentifierAt(resources.Origin)) is not { } identifier) return null;
        return Document(new ApiResourceService.Entry(null, identifier, api.Name, api.Description, api.Scopes, true, ApiResourceService.SourceNexid));
    }

    /// <summary>The hosted document of an organisation's API resource; null when unknown, disabled, or the organisation is not active.</summary>
    public async Task<IReadOnlyDictionary<string, object>?> HostedAsync(string slug, string? resource, CancellationToken ct)
    {
        if (ResourceIndicatorDomain.Normalize(resource) is not { } identifier) return null;
        if (await tenants.GetBySlugAsync(slug, ct) is not { Status: TenantStatusDomain.Active } tenant) return null;
        tenantContext.Set(tenant);
        var catalog = await resources.CatalogAsync(tenant.Id, tenant.Slug, ct);
        return catalog.TryGetValue(identifier, out var entry) && entry.Enabled ? Document(entry) : null;
    }

    /// <summary>The metadata (RFC 9728 §2): what the API is, who issues its tokens, which scopes it accepts, how tokens are sent.</summary>
    public IReadOnlyDictionary<string, object> Document(ApiResourceService.Entry entry)
    {
        var document = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["resource"] = entry.Identifier,
            ["authorization_servers"] = new[] { resources.Issuer },
            ["scopes_supported"] = entry.Scopes,
            ["bearer_methods_supported"] = new[] { "header" },
            ["resource_name"] = entry.Name,
        };
        if (entry.DocumentationUrl is { } documentation) document["resource_documentation"] = documentation;
        if (entry.PolicyUrl is { } policy) document["resource_policy_uri"] = policy;
        if (entry.TermsUrl is { } terms) document["resource_tos_uri"] = terms;
        return document;
    }
}
