using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nexid.Auth.Messaging;
using Nexid.Common.Persistence;
using Nexid.Common.Persistence.Providers;

namespace Nexid.Auth.Persistence;

/// <summary>
/// The identity platform's part of the common persistence: connection strings <c>Nexid</c> / <c>NexidRead</c>, services
/// in <c>Nexid.*</c>, schema leases <c>nexid.schema.*</c> and the shared bus tables.
/// </summary>
public sealed class AuthDatabasePlatformPersistence : DatabasePlatformPersistence
{
    public static readonly AuthDatabasePlatformPersistence Instance = new();

    private AuthDatabasePlatformPersistence() { }

    public override string ConnectionStringName => "Nexid";
    public override string ReadConnectionStringName => "NexidRead";
    public override string NamespacePrefix => "Nexid.";
    public override string SchemaLeasePrefix => "nexid.schema.";

    public override Task EnsureSharedTablesAsync(DbContext serviceContext, DatabaseOptionsProviders options, string connectionString, ILogger logger,
        CancellationToken ct) =>
        BusSchemaMessaging.EnsureAsync(serviceContext, options, connectionString, logger, ct);
}
