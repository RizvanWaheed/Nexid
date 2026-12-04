using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Passkey.Application.Abstractions;
using Nexid.Auth.Passkey.Domain;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Passkey.Infrastructure.Persistence;

public sealed class PasskeyDbContextPersistence(DbContextOptions<PasskeyDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IPasskeyDbContextAbstractions
{
    public const string SchemaName = "passkey";
    public override string Schema => SchemaName;

    public DbSet<WebAuthnCredential> Credentials => Set<WebAuthnCredential>();

    protected override void ConfigureModel(ModelBuilder b) =>
        b.Entity<WebAuthnCredential>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.CredentialId }).IsUnique();
            e.HasIndex(x => x.UserId);
        });
}
