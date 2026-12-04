using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.WsFederation.Application.Abstractions;
using Nexid.Protocol.WsFederation.Application.Contracts;
using Nexid.Protocol.WsFederation.Domain;

namespace Nexid.Protocol.WsFederation.Application.Services;

/// <summary>Per-tenant token-signing key of the STS; auto-created, rotated 30 days before expiry, previous key published until it expires.</summary>
public sealed class WsFedSigningKeyService(IWsFedDbContextAbstractions db, IWsFedTokenWriterAbstractions writer, ISecretProtectorSecurity protector, TimeProvider time)
{
    public async Task<WsFedKeyMaterialContracts> GetActiveAsync(TenantInfoTenancy tenant, CancellationToken ct)
    {
        var key = await db.SigningKeys.Where(k => k.IsActive).OrderByDescending(k => k.CreatedAt).FirstOrDefaultAsync(ct);
        if (key is null || key.NeedsRotation(time.GetUtcNow())) key = await CreateAsync(tenant, key, ct);
        return new WsFedKeyMaterialContracts(key.CertificatePem, protector.Unprotect(key.ProtectedPrivateKey)
                                                        ?? throw new InvalidOperationException("The WS-Federation signing key cannot be decrypted."));
    }

    public async Task<IReadOnlyList<string>> GetPublishedAsync(TenantInfoTenancy tenant, CancellationToken ct)
    {
        await GetActiveAsync(tenant, ct);
        var now = time.GetUtcNow();
        return await db.SigningKeys.Where(k => k.NotAfter > now).OrderByDescending(k => k.IsActive).ThenByDescending(k => k.CreatedAt)
            .Select(k => k.CertificatePem).ToListAsync(ct);
    }

    private async Task<WsFedSigningKey> CreateAsync(TenantInfoTenancy tenant, WsFedSigningKey? previous, CancellationToken ct)
    {
        var (pem, privateKey, notAfter) = writer.CreateSigningCertificate($"Nexid WS-Federation {tenant.Slug}");
        var key = new WsFedSigningKey
        {
            TenantId = tenant.Id, CertificatePem = pem, ProtectedPrivateKey = protector.Protect(privateKey)!, NotAfter = notAfter, IsActive = true,
            CreatedAt = time.GetUtcNow(),
        };
        if (previous is not null) previous.IsActive = false;
        db.SigningKeys.Add(key);
        try
        {
            await db.SaveChangesAsync(ct);
            return key;
        }
        catch (DbUpdateException)
        {
            db.SigningKeys.Entry(key).State = EntityState.Detached;
            if (previous is not null) db.SigningKeys.Entry(previous).State = EntityState.Detached;
            return await db.SigningKeys.AsNoTracking().Where(k => k.IsActive).OrderByDescending(k => k.CreatedAt).FirstAsync(ct);
        }
    }
}
