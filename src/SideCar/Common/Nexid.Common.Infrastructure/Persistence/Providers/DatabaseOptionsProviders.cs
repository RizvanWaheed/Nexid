namespace Nexid.Common.Persistence.Providers;

/// <summary>
/// Configuration section <c>Database</c>. All services of one deployment must use the same provider and the same
/// database (or the same server for PostgreSQL / SQL Server schemas), because they share the platform's tables (event bus, leases).
/// </summary>
public sealed class DatabaseOptionsProviders
{
    public const string Section = "Database";

    /// <summary>PostgreSql (default), SqlServer, Oracle or MySql.</summary>
    public DatabaseProvider Provider { get; set; } = DatabaseProvider.PostgreSql;

    /// <summary>
    /// Name under <c>ConnectionStrings</c> of the primary (read-write) database. Default per platform
    /// (<see cref="DatabasePlatformPersistence.ConnectionStringName"/>): <c>Nexid</c> for identity, <c>Authz</c> for authorization.
    /// </summary>
    public string ConnectionStringName { get; set; } = "Nexid";

    /// <summary>
    /// Optional name under <c>ConnectionStrings</c> of a read replica used by query handlers
    /// (<c>[FromKeyedServices(DataSources.Read)]</c>), for example an Always On readable secondary with
    /// <c>ApplicationIntent=ReadOnly</c>. When the connection string is absent, queries read the primary. Default per
    /// platform: <c>NexidRead</c> for identity, <c>AuthzRead</c> for authorization.
    /// </summary>
    public string ReadConnectionStringName { get; set; } = "NexidRead";

    /// <summary>
    /// Connection attempts at start-up, 2 s apart, before the service gives up (default 30, one minute). Raise it when the
    /// database starts with the stack, e.g. Oracle Free in a container (the Aspire AppHost sets 150).
    /// </summary>
    public int StartupConnectAttempts { get; set; } = 30;

    /// <summary>Command timeout in seconds (provider default when null).</summary>
    public int? CommandTimeoutSeconds { get; set; }

    /// <summary>
    /// Retries transient failures (failover, deadlock victim, connection reset). Nexid's own transactions run inside the
    /// execution strategy, so this is safe to enable; recommended for SQL Server Always On and managed cloud databases.
    /// </summary>
    public bool EnableRetryOnFailure { get; set; }

    /// <summary>Maximum retries of one operation when <see cref="EnableRetryOnFailure"/> is on.</summary>
    public int MaxRetryCount { get; set; } = 6;

    /// <summary>Upper bound of the exponential back-off between retries, in seconds.</summary>
    public int MaxRetryDelaySeconds { get; set; } = 30;

    /// <summary>
    /// Assembly holding this service's EF Core migrations for the selected provider, e.g.
    /// <c>Nexid.Directory.Migrations.SqlServer</c>. <c>{Service}</c> and <c>{Provider}</c> placeholders are expanded.
    /// When no migrations are found, the schema is created from the model on first start.
    /// </summary>
    public string? MigrationsAssembly { get; set; }

    /// <summary>Creates the database itself when it does not exist (development; production databases are provisioned by DBAs).</summary>
    public bool CreateDatabaseIfMissing { get; set; }

    /// <summary>Logs SQL parameter values (development only).</summary>
    public bool EnableSensitiveDataLogging { get; set; }
}
