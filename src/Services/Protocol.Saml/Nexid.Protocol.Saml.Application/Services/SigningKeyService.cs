using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Abstractions;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Domain;

namespace Nexid.Protocol.Saml.Application.Services;

/// <summary>
/// Tenant signing keys: created on first use, rotated 30 days before expiry. The previous key stays in metadata until it
/// expires so service providers that refresh metadata pick up the new one without an outage.
/// </summary>
public sealed class SigningKeyService(ISamlDbContextAbstractions db, ICertificateFactoryAbstractions certificates, ISecretProtectorSecurity protector, IAuditPublisherAuditing audit, TimeProvider time)
{
    public async Task<SamlKeyMaterialContracts> GetActiveAsync(TenantInfoTenancy tenant, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var key = await db.SigningKeys.Where(k => k.IsActive).OrderByDescending(k => k.CreatedAt).FirstOrDefaultAsync(ct);
        if (key is null || key.NeedsRotation(now)) key = await CreateAsync(tenant, key, ct);
        return new SamlKeyMaterialContracts(key.CertificatePem, protector.Unprotect(key.ProtectedPrivateKey)
                                                         ?? throw new InvalidOperationException("The SAML signing key cannot be decrypted (Data Protection key ring)."));
    }

    public async Task<IReadOnlyList<string>> GetPublishedAsync(TenantInfoTenancy tenant, CancellationToken ct)
    {
        await GetActiveAsync(tenant, ct); // ensures a key exists
        var now = time.GetUtcNow();
        return await db.SigningKeys.Where(k => k.NotAfter > now).OrderByDescending(k => k.IsActive).ThenByDescending(k => k.CreatedAt)
            .Select(k => k.CertificatePem).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CertificateViewContracts>> ListAsync(TenantInfoTenancy tenant, CancellationToken ct)
    {
        await GetActiveAsync(tenant, ct);
        var now = time.GetUtcNow();
        var keys = await db.SigningKeys.AsNoTracking().Where(k => k.NotAfter > now).OrderByDescending(k => k.CreatedAt).ToListAsync(ct);
        return keys.Select(k => new CertificateViewContracts(certificates.Thumbprint(k.CertificatePem), k.NotAfter, k.IsActive, k.CertificatePem)).ToList();
    }

    public async Task RotateAsync(TenantInfoTenancy tenant, CancellationToken ct)
    {
        var current = await db.SigningKeys.Where(k => k.IsActive).OrderByDescending(k => k.CreatedAt).FirstOrDefaultAsync(ct);
        await CreateAsync(tenant, current, ct);
        await audit.RecordAsync(new AuditEntryAuditing("admin.saml.signing_key_rotated") { TargetType = "tenant", TargetId = tenant.Id.ToString() }, ct);
    }

    private async Task<TenantSigningKey> CreateAsync(TenantInfoTenancy tenant, TenantSigningKey? previous, CancellationToken ct)
    {
        var (pem, privateKey, notAfter) = certificates.CreateSigningCertificate($"Nexid SAML {tenant.Slug}");
        var key = new TenantSigningKey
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
            // Another replica created the key concurrently (unique active key per tenant): use theirs.
            db.SigningKeys.Entry(key).State = EntityState.Detached;
            if (previous is not null) db.SigningKeys.Entry(previous).State = EntityState.Detached;
            return await db.SigningKeys.AsNoTracking().Where(k => k.IsActive).OrderByDescending(k => k.CreatedAt).FirstAsync(ct);
        }
    }
}
