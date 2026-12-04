using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Password.Application.Abstractions;
using Nexid.Auth.Password.Domain;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Password.Infrastructure.Persistence;

public sealed class PasswordDbContextPersistence(DbContextOptions<PasswordDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IPasswordDbContextAbstractions
{
    public const string SchemaName = "password";
    public override string Schema => SchemaName;

    public DbSet<PasswordCredential> Credentials => Set<PasswordCredential>();
    public DbSet<VerificationToken> Tokens => Set<VerificationToken>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<PasswordCredential>(e => e.HasKey(x => x.UserId));
        b.Entity<VerificationToken>(e =>
        {
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.HasIndex(x => new { x.UserId, x.Purpose });
            e.HasIndex(x => x.ExpiresAt);
        });
    }
}
