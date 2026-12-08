using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Domain;
using Nexid.Bio.Services;

namespace Nexid.Bio.Persistence;

/// <summary>
/// The database of one modality service: templates, subject replicas and the operation log, in schema (or table prefix)
/// <c>bio_{modality}</c> of the shared Nexid database, plus the event bus tables.
/// </summary>
public sealed class BiometricDbContextPersistence(DbContextOptions<BiometricDbContextPersistence> options, ITenantContextTenancy tenant, CurrentModalityService modality)
    : ServiceDbContextPersistence(options, tenant), IBiometricDbContextAbstractions
{
    public override string Schema => modality.Route.Schema;

    public DbSet<BiometricTemplate> Templates => Set<BiometricTemplate>();
    public DbSet<SubjectReplica> SubjectReplicas => Set<SubjectReplica>();
    public DbSet<BiometricOperation> Operations => Set<BiometricOperation>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<BiometricTemplate>(e =>
        {
            e.ToTable("templates");
            e.HasKey(x => x.Id);
            e.Property(x => x.Algorithm).HasMaxLength(BiometricTemplate.AlgorithmMaxLength);
            e.Property(x => x.KeyId).HasMaxLength(BiometricTemplate.KeyIdMaxLength);
            e.HasIndex(x => new { x.TenantId, x.SubjectId });
            e.HasIndex(x => new { x.TenantId, x.Algorithm });
            e.HasIndex(x => x.KeyId);
        });
        b.Entity<SubjectReplica>(e =>
        {
            e.ToTable("subject_replicas");
            e.HasKey(x => new { x.TenantId, x.SubjectId });
            e.Property(x => x.ExternalId).HasMaxLength(SubjectReplica.ExternalIdMaxLength);
            e.Property(x => x.Version).IsConcurrencyToken();
            e.Ignore(x => x.IsActive);
            e.HasIndex(x => new { x.TenantId, x.UserId });
        });
        b.Entity<BiometricOperation>(e =>
        {
            e.ToTable("operations");
            e.HasKey(x => x.Id);
            e.Property(x => x.ReasonCode).HasMaxLength(BiometricOperation.ReasonCodeMaxLength);
            e.Property(x => x.Actor).HasMaxLength(BiometricOperation.ActorMaxLength);
            e.HasIndex(x => new { x.TenantId, x.SubjectId, x.Kind, x.OccurredAt });
            e.HasIndex(x => new { x.TenantId, x.OccurredAt });
        });
    }
}
