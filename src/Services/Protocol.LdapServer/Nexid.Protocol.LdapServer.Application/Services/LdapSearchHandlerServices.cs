using System.Buffers.Binary;
using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.LdapServer.Application.Abstractions;
using Nexid.Protocol.LdapServer.Application.Contracts;
using Nexid.Protocol.LdapServer.Domain;
using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.LdapServer.Application.Services;

/// <summary>
/// Search (RFC 4511 §4.5) over the bound application's subtree. Anonymous clients may read only the root DSE. Bases above
/// the subtree (suffix, tenant) are allowed and scoped down to it; anything else does not exist for the caller.
/// </summary>
public sealed class LdapSearchHandlerServices(ILdapServerDbContextAbstractions db, ITenantDirectoryTenancy tenants, ITenantContextTenancy tenantContext, LdapTreeCacheServices trees, LdapDit dit,
    LdapServerSettingsContracts settings)
{
    public async Task<LdapSearchResponseContracts> SearchAsync(LdapConnectionStateContracts state, LdapSearchRequestContracts request, CancellationToken ct)
    {
        if (!DistinguishedName.TryParse(request.BaseDn, out var baseDn))
            return new LdapSearchResponseContracts([], LdapOperationResultContracts.Error(LdapResultCode.InvalidDnSyntax, "Invalid base DN."));

        if (baseDn.IsRoot && request.Scope == SearchScope.BaseObject)
        {
            var dse = LdapTreeBuilderServices.RootDse(dit, settings.TlsAvailable);
            var hit = request.Filter.Matches(dse) == true ? [Project(dse, request)] : Array.Empty<LdapSearchResultEntryContracts>();
            return new LdapSearchResponseContracts(hit, LdapOperationResultContracts.Success);
        }
        if (state.Identity == LdapIdentityKindContracts.Anonymous)
            return new LdapSearchResponseContracts([], LdapOperationResultContracts.Error(LdapResultCode.InsufficientAccessRights, "Bind before searching."));

        var context = await ContextAsync(state, ct);
        if (context is null) return new LdapSearchResponseContracts([], LdapOperationResultContracts.Error(LdapResultCode.Unavailable, "The application is no longer available."));
        var (tenant, config) = context.Value;
        var tree = await trees.GetAsync(tenant, config, ct);
        var subtree = dit.Application(tenant.Slug, config.Organization);

        var visible = Visible(state, config, subtree);
        var baseEntry = tree.Find(baseDn);
        if (baseEntry is null || !visible(baseEntry))
            return new LdapSearchResponseContracts([], new LdapOperationResultContracts(LdapResultCode.NoSuchObject, MatchedDn(tree, baseDn, visible), "No such object."));

        IEnumerable<DirectoryEntry> candidates = request.Scope switch
        {
            SearchScope.BaseObject => [baseEntry],
            SearchScope.SingleLevel => tree.Entries.Where(e => e.Dn.Depth == baseDn.Depth + 1 && e.Dn.IsWithin(baseDn)),
            _ => tree.Entries.Where(e => e.Dn.IsWithin(baseDn)),
        };
        var matches = candidates.Where(e => visible(e) && request.Filter.Matches(e) == true).ToList();

        if (request.Paging is { } paging)
        {
            var offset = paging.Cookie.Length == 4 ? BinaryPrimitives.ReadInt32BigEndian(paging.Cookie) : 0;
            var size = Math.Clamp(paging.Size <= 0 ? settings.MaxSizeLimit : paging.Size, 1, settings.MaxSizeLimit);
            var page = matches.Skip(offset).Take(size).Select(e => Project(e, request)).ToList();
            var next = offset + page.Count;
            var cookie = next < matches.Count ? Cookie(next) : [];
            return new LdapSearchResponseContracts(page, LdapOperationResultContracts.Success, cookie);
        }

        var limit = request.SizeLimit > 0 ? Math.Min(request.SizeLimit, settings.MaxSizeLimit) : settings.MaxSizeLimit;
        var results = matches.Take(limit).Select(e => Project(e, request)).ToList();
        return new LdapSearchResponseContracts(results, matches.Count > limit
            ? LdapOperationResultContracts.Error(LdapResultCode.SizeLimitExceeded, $"More than {limit} entries match; use the paged results control.")
            : LdapOperationResultContracts.Success);
    }

    public async Task<LdapOperationResultContracts> CompareAsync(LdapConnectionStateContracts state, LdapCompareRequestContracts request, CancellationToken ct)
    {
        if (state.Identity == LdapIdentityKindContracts.Anonymous) return LdapOperationResultContracts.Error(LdapResultCode.InsufficientAccessRights, "Bind before comparing.");
        if (!DistinguishedName.TryParse(request.Dn, out var dn)) return LdapOperationResultContracts.Error(LdapResultCode.InvalidDnSyntax, "Invalid DN.");
        if (await ContextAsync(state, ct) is not { } context) return LdapOperationResultContracts.Error(LdapResultCode.Unavailable, "Unavailable.");
        var (tenant, config) = context;
        var tree = await trees.GetAsync(tenant, config, ct);
        var visible = Visible(state, config, dit.Application(tenant.Slug, config.Organization));
        if (tree.Find(dn) is not { } entry || !visible(entry)) return LdapOperationResultContracts.Error(LdapResultCode.NoSuchObject, "No such object.");
        if (!entry.Has(request.Attribute) || !IsReadable(config, request.Attribute))
            return LdapOperationResultContracts.Error(LdapResultCode.NoSuchAttribute, "No such attribute.");
        return entry.Get(request.Attribute).Any(v => DirectoryEntry.ValueEquals(request.Attribute, v, request.Value))
            ? new LdapOperationResultContracts(LdapResultCode.CompareTrue)
            : new LdapOperationResultContracts(LdapResultCode.CompareFalse);
    }

    private async Task<(TenantInfoTenancy Tenant, LdapApplicationConfig Config)?> ContextAsync(LdapConnectionStateContracts state, CancellationToken ct)
    {
        var tenant = await tenants.GetByIdAsync(state.TenantId!.Value, ct);
        if (tenant is not { Status: TenantStatusDomain.Active }) return null;
        tenantContext.Set(tenant);
        var config = await db.Applications.AsNoTracking().FirstOrDefaultAsync(a => a.ApplicationId == state.ApplicationId, ct);
        return config is null || config.Organization != state.Organization ? null : (tenant, config);
    }

    /// <summary>
    /// Service accounts see the whole application subtree and its ancestors; end users (unless allowed to search) only
    /// the containers, their own entry and the groups.
    /// </summary>
    private static Func<DirectoryEntry, bool> Visible(LdapConnectionStateContracts state, LdapApplicationConfig config, DistinguishedName subtree)
    {
        var ancestors = new HashSet<string>(StringComparer.Ordinal);
        for (var d = subtree; d is not null && !d.IsRoot; d = d.Parent) ancestors.Add(d.Normalized);
        if (state.Identity == LdapIdentityKindContracts.ServiceAccount || config.UsersCanSearch)
            return e => ancestors.Contains(e.Dn.Normalized) || e.Dn.IsWithin(subtree);
        var self = state.BoundDn!;
        return e => ancestors.Contains(e.Dn.Normalized)
                    || e.Dn.Equals(self)
                    || e.Dn.IsWithin(subtree) && !e.Get("objectClass").Contains("inetOrgPerson", StringComparer.OrdinalIgnoreCase);
    }

    private static string MatchedDn(LdapTreeContracts tree, DistinguishedName dn, Func<DirectoryEntry, bool> visible)
    {
        for (var d = dn.Parent; d is not null && !d.IsRoot; d = d.Parent)
            if (tree.Find(d) is { } e && visible(e)) return e.Dn.ToString();
        return "";
    }

    private static bool IsReadable(LdapApplicationConfig config, string attribute) =>
        DirectoryEntry.Canonical(attribute) is "uid" or "cn" or "objectClass" or "entryUUID" or "member" or "description" or "o" or "ou" or "dc" or "sn"
        || config.ReleasedAttributes.Contains(DirectoryEntry.Canonical(attribute), StringComparer.OrdinalIgnoreCase);

    private static byte[] Cookie(int offset)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(bytes, offset);
        return bytes;
    }

    /// <summary>Attribute selection (RFC 4511 §4.5.1.8): none → all user attributes, "*" user, "+" operational, "1.1" no attributes.</summary>
    private static LdapSearchResultEntryContracts Project(DirectoryEntry entry, LdapSearchRequestContracts request)
    {
        var requested = request.Attributes;
        var all = requested.Count == 0 || requested.Contains("*");
        var operational = requested.Contains("+");
        var named = new HashSet<string>(requested.Where(a => a is not ("*" or "+" or "1.1")).Select(DirectoryEntry.Canonical), StringComparer.OrdinalIgnoreCase);
        var attributes = entry.Attributes
            .Where(kv => named.Contains(kv.Key) || (DirectoryEntry.IsOperational(kv.Key) ? operational : all))
            .Select(kv => new KeyValuePair<string, IReadOnlyList<string>>(kv.Key, request.TypesOnly ? [] : kv.Value))
            .ToList();
        return new LdapSearchResultEntryContracts(entry.Dn.ToString(), attributes);
    }
}
