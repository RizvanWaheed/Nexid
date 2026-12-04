using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nexid.Common.Persistence.Providers;

namespace Nexid.Common.Persistence;

/// <summary>
/// What a platform (identity or authorization) adds to the common persistence: its default connection-string names,
/// its namespace prefix, the prefix of its schema leases and the shared tables every service of the platform maps.
/// Passed to <see cref="TenantDatabaseExtensionsPersistence.AddTenantDatabase{TContext}"/> and registered as a singleton
/// for <see cref="DatabaseInitializerPersistence"/>.
/// </summary>
public abstract class DatabasePlatformPersistence
{
    /// <summary>Default of <see cref="DatabaseOptionsProviders.ConnectionStringName"/> (<c>Database:ConnectionStringName</c> overrides it).</summary>
    public abstract string ConnectionStringName { get; }

    /// <summary>Default of <see cref="DatabaseOptionsProviders.ReadConnectionStringName"/>.</summary>
    public abstract string ReadConnectionStringName { get; }

    /// <summary>
    /// Namespace prefix of the platform's services, stripped to get the service name used in
    /// <c>Database:MigrationsAssembly</c> (<c>Nexid.</c> gives <c>Directory</c>, <c>Nexid.Authz.</c> gives <c>Rbac</c>).
    /// </summary>
    public abstract string NamespacePrefix { get; }

    /// <summary>Prefix of the lease that serialises schema creation across replicas (followed by the service schema).</summary>
    public abstract string SchemaLeasePrefix { get; }

    /// <summary>Creates the platform's shared tables (lease table included) when missing; concurrent starts must be harmless.</summary>
    public abstract Task EnsureSharedTablesAsync(DbContext serviceContext, DatabaseOptionsProviders options, string connectionString, ILogger logger,
        CancellationToken ct);

    /// <summary>Applies the platform defaults; bound configuration runs afterwards and wins.</summary>
    internal void ApplyDefaults(DatabaseOptionsProviders options)
    {
        options.ConnectionStringName = ConnectionStringName;
        options.ReadConnectionStringName = ReadConnectionStringName;
    }
}
