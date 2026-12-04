using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Nexid.Common.Persistence.Leases;
using Nexid.Common.Persistence.Providers;
using Nexid.Common.Persistence;

namespace Nexid.Authz.Persistence;

/// <summary>
/// The shared <c>authz_meta</c> schema: the lease table every service uses to serialise schema creation across replicas.
/// Every service maps it (excluded from its own migrations); <see cref="MetaDbContextPersistence"/> owns and creates it.
/// </summary>
public static class MetaModelPersistence
{
    public const string Schema = "authz_meta";

    public static void Configure(ModelBuilder b, bool owner) =>
        b.Entity<DistributedLease>(e =>
        {
            e.ToTable("leases", Schema, t => { if (!owner) t.ExcludeFromMigrations(); });
            e.HasKey(x => x.Name);
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(200);
            e.Property(x => x.Owner).HasColumnName("owner").HasMaxLength(200);
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at");
        });

    /// <summary>Creates the meta tables with the provider's DDL when missing; concurrent starts are harmless.</summary>
    public static async Task EnsureAsync(DbContext serviceContext, DatabaseOptionsProviders options, string connectionString, ILogger logger, CancellationToken ct)
    {
        if (await serviceContext.TableExistsAsync(Schema, "leases", ct)) return;
        var metaOptions = new DbContextOptionsBuilder<MetaDbContextPersistence>();
        metaOptions.UseNexidDatabase(options, connectionString, Schema, "meta");
        await using var meta = new MetaDbContextPersistence(metaOptions.Options);
        try
        {
            logger.LogInformation("Creating the shared {Schema} tables", Schema);
            await meta.GetService<IRelationalDatabaseCreator>().CreateTablesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // C# does not allow await in an exception filter: check here and rethrow when it is a real failure.
            if (!(await serviceContext.TableExistsAsync(Schema, "leases", ct))) throw;
            logger.LogDebug(ex, "Meta tables were created concurrently by another service");
        }
    }
}

/// <summary>Owner of the shared meta tables; used only to create them.</summary>
public sealed class MetaDbContextPersistence(DbContextOptions<MetaDbContextPersistence> options) : DbContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        PortableModelPersistence.ConfigureConventions(configurationBuilder, this.Dialect());

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var dialect = this.Dialect();
        if (dialect.SupportsSchemas) modelBuilder.HasDefaultSchema(MetaModelPersistence.Schema);
        MetaModelPersistence.Configure(modelBuilder, owner: true);
        PortableModelPersistence.Apply(modelBuilder, dialect, MetaModelPersistence.Schema);
    }
}
