using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Nexid.Common.Persistence.Providers;

public static class DatabaseProviderExtensionsProviders
{
    /// <summary>Migrations history table: one per service, in its schema (or prefixed when the engine has no schemas).</summary>
    public const string MigrationsHistoryTable = "__ef_migrations";

    /// <summary>Configures the EF Core provider selected by <see cref="DatabaseOptionsProviders.Provider"/> for a service that owns <paramref name="schema"/>.</summary>
    public static DbContextOptionsBuilder UseNexidDatabase(this DbContextOptionsBuilder builder, DatabaseOptionsProviders options, string connectionString,
        string schema, string serviceName)
    {
        var dialect = SqlDialectsProviders.For(options.Provider);
        var (historySchema, historyTable) = dialect.MapTable(schema, MigrationsHistoryTable);
        var migrations = options.MigrationsAssembly?.Replace("{Service}", serviceName, StringComparison.Ordinal)
            .Replace("{Provider}", options.Provider.ToString(), StringComparison.Ordinal);
        var delay = TimeSpan.FromSeconds(options.MaxRetryDelaySeconds);

        // The relational settings are applied on each provider's public builder: a generic helper over
        // RelationalDbContextOptionsBuilder<TBuilder, TExtension> names the providers' internal *OptionsExtension types (EF1001).

        switch (options.Provider)
        {
            case DatabaseProvider.PostgreSql:
                builder.UseNpgsql(connectionString, o =>
                {
                    o.MigrationsHistoryTable(historyTable, historySchema);
                    if (options.CommandTimeoutSeconds is int timeout) o.CommandTimeout(timeout);
                    if (!string.IsNullOrWhiteSpace(migrations)) o.MigrationsAssembly(migrations);
                    if (options.EnableRetryOnFailure) o.EnableRetryOnFailure(options.MaxRetryCount, delay, Array.Empty<string>());
                });
                break;
            case DatabaseProvider.SqlServer:
                builder.UseSqlServer(connectionString, o =>
                {
                    o.MigrationsHistoryTable(historyTable, historySchema);
                    if (options.CommandTimeoutSeconds is int timeout) o.CommandTimeout(timeout);
                    if (!string.IsNullOrWhiteSpace(migrations)) o.MigrationsAssembly(migrations);
                    if (options.EnableRetryOnFailure) o.EnableRetryOnFailure(options.MaxRetryCount, delay, Array.Empty<int>());
                });
                break;
            case DatabaseProvider.Oracle:
                builder.UseOracle(connectionString, o =>
                {
                    o.MigrationsHistoryTable(historyTable, historySchema);
                    if (options.CommandTimeoutSeconds is int timeout) o.CommandTimeout(timeout);
                    if (!string.IsNullOrWhiteSpace(migrations)) o.MigrationsAssembly(migrations);
                    if (options.EnableRetryOnFailure) o.ExecutionStrategy(d => new NexidRetryingExecutionStrategyProviders(d, options.MaxRetryCount, delay));
                });
                break;
            case DatabaseProvider.MySql:
                builder.UseMySQL(connectionString, o =>
                {
                    o.MigrationsHistoryTable(historyTable, historySchema);
                    if (options.CommandTimeoutSeconds is int timeout) o.CommandTimeout(timeout);
                    if (!string.IsNullOrWhiteSpace(migrations)) o.MigrationsAssembly(migrations);
                    if (options.EnableRetryOnFailure) o.ExecutionStrategy(d => new NexidRetryingExecutionStrategyProviders(d, options.MaxRetryCount, delay));
                });
                break;
            default:
                throw new NotSupportedException($"Database provider {options.Provider} is not supported.");
        }

        if (options.EnableSensitiveDataLogging) builder.EnableSensitiveDataLogging();
        return builder;
    }
}
