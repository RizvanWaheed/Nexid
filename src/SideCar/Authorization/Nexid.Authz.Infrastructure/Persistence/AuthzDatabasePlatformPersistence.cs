using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nexid.Common.Persistence;
using Nexid.Common.Persistence.Providers;

namespace Nexid.Authz.Persistence;

/// <summary>
/// The authorization platform's part of the common persistence: connection strings <c>Authz</c> / <c>AuthzRead</c>,
/// services in <c>Nexid.Authz.*</c>, schema leases <c>authz.schema.*</c> and the shared <c>authz_meta</c> tables.
/// </summary>
public sealed class AuthzDatabasePlatformPersistence : DatabasePlatformPersistence
{
    public static readonly AuthzDatabasePlatformPersistence Instance = new();

    private AuthzDatabasePlatformPersistence() { }

    public override string ConnectionStringName => "Authz";
    public override string ReadConnectionStringName => "AuthzRead";
    public override string NamespacePrefix => "Nexid.Authz.";
    public override string SchemaLeasePrefix => "authz.schema.";

    public override Task EnsureSharedTablesAsync(DbContext serviceContext, DatabaseOptionsProviders options, string connectionString, ILogger logger,
        CancellationToken ct) =>
        MetaModelPersistence.EnsureAsync(serviceContext, options, connectionString, logger, ct);
}
