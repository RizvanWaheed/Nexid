using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Common.Persistence;

namespace Nexid.Auth.Messaging;

/// <summary>Owner of the shared bus tables; used only to create them (with the provider's DDL) when they are missing.</summary>
public sealed class BusDbContextMessaging(DbContextOptions<BusDbContextMessaging> options) : DbContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        PortableModelPersistence.ConfigureConventions(configurationBuilder, this.Dialect());

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var dialect = this.Dialect();
        if (dialect.SupportsSchemas) modelBuilder.HasDefaultSchema(BusModelMessaging.Schema);
        BusModelMessaging.Configure(modelBuilder, owner: true);
        PortableModelPersistence.Apply(modelBuilder, dialect, BusModelMessaging.Schema);
    }
}
