using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Common.Persistence.Providers;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Abstractions;
using Nexid.Protocol.Saml.Domain;
using Nexid.Common.Persistence;

namespace Nexid.Protocol.Saml.Infrastructure.Persistence;

public sealed class SamlDbContextPersistence(DbContextOptions<SamlDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), ISamlDbContextAbstractions
{
    public const string SchemaName = "saml";
    public override string Schema => SchemaName;

    public DbSet<SamlServiceProvider> ServiceProviders => Set<SamlServiceProvider>();
    public DbSet<SamlIdentityProvider> IdentityProviders => Set<SamlIdentityProvider>();
    public DbSet<SamlExternalLink> Links => Set<SamlExternalLink>();
    public DbSet<SamlParticipation> Participations => Set<SamlParticipation>();
    public DbSet<SamlLogoutChain> LogoutChains => Set<SamlLogoutChain>();
    public DbSet<TenantSigningKey> SigningKeys => Set<TenantSigningKey>();
    public DbSet<ConsumedAssertion> ConsumedAssertions => Set<ConsumedAssertion>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<SamlServiceProvider>(e =>
        {
            e.ToTable("ServiceProviders");
            e.Property(x => x.EntityId).HasMaxLength(1024);
            e.HasIndex(x => new { x.TenantId, x.EntityId }).IsUnique();
            e.HasIndex(x => x.ApplicationId).IsUnique();
            e.OwnsManyJson(x => x.AssertionConsumerServices, Dialect);
        });
        b.Entity<SamlIdentityProvider>(e =>
        {
            e.ToTable("IdentityProviders");
            e.Property(x => x.EntityId).HasMaxLength(1024);
            e.Property(x => x.DisplayName).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.EntityId }).IsUnique();
            e.OwnsJson(x => x.AttributeMap, Dialect);
        });
        b.Entity<SamlExternalLink>(e =>
        {
            e.ToTable("ExternalLinks");
            e.Property(x => x.NameId).HasMaxLength(512);
            e.HasIndex(x => new { x.IdentityProviderId, x.NameId }).IsUnique();
            e.HasIndex(x => x.UserId);
        });
        b.Entity<SamlParticipation>(e =>
        {
            e.ToTable("Participations");
            e.HasIndex(x => x.SessionId);
            e.HasIndex(x => new { x.ServiceProviderId, x.NameId });
            e.HasIndex(x => x.CreatedAt);
        });
        b.Entity<SamlLogoutChain>(e =>
        {
            e.ToTable("LogoutChains");
            e.HasIndex(x => x.ExpiresAt);
        });
        b.Entity<TenantSigningKey>(e =>
        {
            e.ToTable("SigningKeys");
            // One active key per tenant: concurrent first-use creation by two replicas resolves to one key.
            e.HasUniqueIndexWhere(Dialect, IndexConditionProviders.IsTrue(nameof(TenantSigningKey.IsActive)), nameof(TenantSigningKey.TenantId));
        });
        b.Entity<ConsumedAssertion>(e =>
        {
            e.ToTable("ConsumedAssertions");
            e.HasKey(x => x.Key);
            e.Property(x => x.Key).HasMaxLength(1300);
            e.HasIndex(x => x.ExpiresAt);
        });
    }
}
