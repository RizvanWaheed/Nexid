using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Scim.Application.Abstractions;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.Scim.Application.Services;

/// <summary>Provisioning clients and their bearer tokens; token authentication of SCIM requests.</summary>
public sealed class ScimClientService(IScimDbContextAbstractions db, ITenantDirectoryTenancy tenants, ITenantContextTenancy tenantContext, IAuditPublisherAuditing audit, TimeProvider time)
{
    public static string BaseUrl(Uri origin, string tenantSlug) => new Uri(origin, $"scim/v2/{Uri.EscapeDataString(tenantSlug)}").ToString();

    /// <summary>Resolves the caller from "Authorization: Bearer nxscim_…" and enters its tenant. Null when the token is unknown.</summary>
    public async Task<ScimCallerContracts?> AuthenticateAsync(string? token, string tenantSlug, Uri origin, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(token) || !token.StartsWith(ScimClient.TokenPrefix, StringComparison.Ordinal) || token.Length > 200) return null;
        var hash = ScimClient.Hash(token);
        var client = await db.Clients.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.TokenHash == hash, ct);
        var now = time.GetUtcNow();
        if (client is null || !client.IsUsable(now)) return null;
        var tenant = await tenants.GetByIdAsync(client.TenantId, ct);
        // The token is bound to its tenant: a valid token presented on another tenant's URL is rejected.
        if (tenant is not { Status: TenantStatusDomain.Active } || !string.Equals(tenant.Slug, tenantSlug, StringComparison.OrdinalIgnoreCase)) return null;
        tenantContext.Set(tenant);
        if (client.LastUsedAt is null || client.LastUsedAt < now.AddMinutes(-5))
        {
            client.LastUsedAt = now;
            await db.SaveChangesAsync(ct);
        }
        return new ScimCallerContracts(client.Id, tenant.Id, tenant.Slug, BaseUrl(origin, tenant.Slug));
    }

    public async Task<IReadOnlyList<ScimClientViewContracts>> ListAsync(Uri origin, CancellationToken ct)
    {
        var slug = tenantContext.Require().Slug;
        return (await db.Clients.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct)).Select(c => View(c, BaseUrl(origin, slug))).ToList();
    }

    public async Task<ScimClientCreatedContracts> CreateAsync(ScimClientInputContracts input, Uri origin, CancellationToken ct)
    {
        var tenant = tenantContext.Require();
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 100) throw new DomainValidationExceptionDomain("Name is required (max 100 characters).");
        if (input.ExpiresInDays is < 1 or > 1095) throw new DomainValidationExceptionDomain("Expiry must be 1–1095 days.");
        var token = ScimClient.TokenPrefix + SecretGeneratorSecurity.Generate(40);
        var now = time.GetUtcNow();
        var client = new ScimClient
        {
            TenantId = tenant.Id, Name = input.Name.Trim(), TokenHash = ScimClient.Hash(token), TokenHint = ScimClient.Hint(token), CreatedAt = now,
            ExpiresAt = input.ExpiresInDays is int days ? now.AddDays(days) : null,
        };
        db.Clients.Add(client);
        audit.Enqueue(new AuditEntryAuditing("admin.scim_client.created") { TargetType = "scim_client", TargetId = client.Id.ToString(), Data = new { client.Name, client.ExpiresAt } });
        await db.SaveChangesAsync(ct);
        return new ScimClientCreatedContracts(View(client, BaseUrl(origin, tenant.Slug)), token);
    }

    public async Task SetEnabledAsync(Guid id, bool enabled, CancellationToken ct)
    {
        var client = await db.Clients.FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundExceptionDomain("SCIM client");
        client.Enabled = enabled;
        audit.Enqueue(new AuditEntryAuditing(enabled ? "admin.scim_client.enabled" : "admin.scim_client.disabled") { TargetType = "scim_client", TargetId = id.ToString() });
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var client = await db.Clients.FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundExceptionDomain("SCIM client");
        db.Clients.Remove(client);
        audit.Enqueue(new AuditEntryAuditing("admin.scim_client.deleted") { TargetType = "scim_client", TargetId = id.ToString(), Data = new { client.Name } });
        await db.SaveChangesAsync(ct);
    }

    private static ScimClientViewContracts View(ScimClient c, string baseUrl) => new(c.Id, c.Name, c.TokenHint, c.Enabled, c.CreatedAt, c.ExpiresAt, c.LastUsedAt, baseUrl);
}
