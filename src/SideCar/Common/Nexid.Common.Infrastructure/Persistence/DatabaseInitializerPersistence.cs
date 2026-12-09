using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Common.Persistence.Leases;
using Nexid.Common.Persistence.Providers;
using Nexid.Common.Tenancy;

namespace Nexid.Common.Persistence;

public static class DatabaseInitializerPersistence
{
    /// <summary>
    /// Start-up database preparation, identical for every engine:
    /// (1) wait for the server, optionally create the database; (2) create the platform's shared tables if missing
    /// (<see cref="DatabasePlatformPersistence.EnsureSharedTablesAsync"/>: bus tables for identity, meta tables for authorization);
    /// (3) under a lease (one replica at a time): apply this service's migrations, or create its tables from the model
    /// when it has none, plus the functional indexes the engine needs; (4) run the optional hardening statements.
    /// </summary>
    public static async Task InitializeDatabaseAsync<TContext>(this IServiceProvider services,
        Func<ISqlDialectProviders, TContext, IEnumerable<string>>? hardening = null, CancellationToken ct = default)
        where TContext : TenantScopedDbContextPersistence
    {
        await using var scope = services.CreateAsyncScope();
        scope.ServiceProvider.GetService<ITenantScopeTenancy>()?.EnterSystemScope();
        var platform = scope.ServiceProvider.GetRequiredService<DatabasePlatformPersistence>();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<DatabaseOptionsProviders>>().Value;
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var time = scope.ServiceProvider.GetService<TimeProvider>() ?? TimeProvider.System;
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializerPersistence));
        var connectionString = configuration.GetConnectionString(options.ConnectionStringName)!;
        var dialect = db.Dialect();
        var creator = db.GetService<IRelationalDatabaseCreator>();

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                if (options.CreateDatabaseIfMissing && !await creator.ExistsAsync(ct))
                {
                    logger.LogWarning("Creating database (Database:CreateDatabaseIfMissing)");
                    try { await creator.CreateAsync(ct); }
                    catch (Exception ex) when (ex is not OperationCanceledException) { if (!(await creator.ExistsAsync(ct))) throw; /* created concurrently */ }
                }
                await db.Database.OpenConnectionAsync(ct);
                await db.Database.CloseConnectionAsync();
                break;
            }
            catch (Exception ex) when (attempt < Math.Max(1, options.StartupConnectAttempts) && ex is not OperationCanceledException)
            {
                logger.LogWarning("Database not reachable yet ({Attempt}/{Max}): {Message}", attempt, options.StartupConnectAttempts, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(2), time, ct);
            }
        }
        logger.LogInformation("Database provider {Provider}; {Naming}", dialect.Provider,
            dialect.SupportsSchemas ? $"schema \"{db.Schema}\"" : $"table prefix \"{db.Schema}_\"");

        await platform.EnsureSharedTablesAsync(db, options, connectionString, logger, ct);

        var lease = platform.SchemaLeasePrefix + db.Schema;
        if (!await db.AcquireLeaseAsync(lease, TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(10), time, ct))
            throw new InvalidOperationException($"Timed out waiting for the schema lease '{lease}' (another replica is initialising).");
        try
        {
            if (db.Database.GetMigrations().Any())
            {
                await db.Database.MigrateAsync(ct);
            }
            else
            {
                var tables = OwnTables(db.Model);
                var present = 0;
                foreach (var (schema, table) in tables)
                    if (await db.TableExistsAsync(schema, table, ct)) present++;
                if (present == 0)
                {
                    logger.LogWarning("Creating the {Schema} tables from the model (no migrations for {Provider}). Add migrations before production.",
                        db.Schema, dialect.Provider);
                    await creator.CreateTablesAsync(ct);
                    foreach (var statement in FunctionalIndexes(db.Model, dialect))
                        await db.Database.ExecuteSqlRawAsync(statement, ct);
                }
                else if (present < tables.Count)
                {
                    // An upgrade that adds tables to an existing schema (e.g. 1.7 DomainRoutes, consent records): create only the
                    // missing ones, with their indexes and keys, then add missing columns to the others.
                    await CreateMissingTablesAsync(db, dialect, logger, ct);
                    await AddMissingColumnsAsync(db, dialect, logger, ct);
                }
                else
                {
                    await AddMissingColumnsAsync(db, dialect, logger, ct);
                }
            }

            if (hardening is not null)
                foreach (var statement in hardening(dialect, db))
                    await db.Database.ExecuteSqlRawAsync(statement, ct);
        }
        finally
        {
            await db.ReleaseLeaseAsync(lease, CancellationToken.None);
        }
    }

    /// <summary>
    /// Additive upgrade: creates the model's tables that the schema lacks, from EF Core's own create-table operations (so
    /// every provider gets its native DDL), with their indexes, foreign keys and functional indexes. Existing tables are
    /// never touched.
    /// </summary>
    internal static async Task CreateMissingTablesAsync(TenantScopedDbContextPersistence db, ISqlDialectProviders dialect, ILogger logger, CancellationToken ct)
    {
        var missing = new HashSet<(string?, string)>();
        foreach (var (schema, table) in OwnTables(db.Model))
            if (!await db.TableExistsAsync(schema, table, ct)) missing.Add((schema, table));
        if (missing.Count == 0) return;

        var model = db.GetService<IDesignTimeModel>().Model;
        var operations = db.GetService<IMigrationsModelDiffer>().GetDifferences(null, model.GetRelationalModel())
            .Where(op => op switch
            {
                CreateTableOperation t => missing.Contains((t.Schema, t.Name)),
                CreateIndexOperation i => missing.Contains((i.Schema, i.Table)),
                AddForeignKeyOperation f => missing.Contains((f.Schema, f.Table)),
                _ => false,
            })
            .ToList();
        foreach (var (schema, table) in missing) logger.LogWarning("Creating missing table {Schema}.{Table}", schema, table);
        foreach (var command in db.GetService<IMigrationsSqlGenerator>().Generate(operations, model))
            await db.Database.ExecuteSqlRawAsync(command.CommandText, ct);
        foreach (var statement in FunctionalIndexes(db.Model, dialect, missing))
            await db.Database.ExecuteSqlRawAsync(statement, ct);
    }

    /// <summary>
    /// Additive upgrade for schemas created from the model (no migrations): columns that the model has and the table lacks
    /// are added as nullable columns. Existing rows of a column the model declares required (a <c>bool</c> flag, a
    /// <c>Source</c> string, a list) are then set to the value a new entity starts with, so they read as they would have
    /// been written; optional columns (e.g. the tenant <c>Localization</c> document in 1.2) stay null. Nothing is dropped or
    /// altered.
    /// </summary>
    internal static async Task AddMissingColumnsAsync(TenantScopedDbContextPersistence db, ISqlDialectProviders dialect, ILogger logger, CancellationToken ct)
    {
        // The design-time model keeps column store types that the read-optimised runtime model may drop.
        var model = db.GetService<IDesignTimeModel>().Model;
        foreach (var (schema, table, columns) in ModelColumns(model, dialect))
        {
            var existing = await db.ColumnNamesAsync(schema, table, ct);
            foreach (var (column, storeType) in columns)
            {
                if (existing.Contains(column)) continue;
                logger.LogWarning("Adding missing column {Table}.{Column} ({StoreType})", table, column, storeType);
                await db.Database.ExecuteSqlRawAsync(dialect.AddNullableColumn(schema, table, column, storeType), ct);
                if (Backfill(model, schema, table, column) is { } literal)
                {
                    logger.LogWarning("Setting {Table}.{Column} to {Value} on existing rows", table, column, literal);
                    // Identifiers are quoted by the dialect and the literal comes from the provider's type mapping, never from input.
                    var sql = $"UPDATE {dialect.QualifiedTable(schema, table)} SET {dialect.Quote(column)} = {literal} WHERE {dialect.Quote(column)} IS NULL";
                    await db.Database.ExecuteSqlRawAsync(sql, ct);
                }
            }
        }
    }

    /// <summary>
    /// The SQL literal existing rows get for a newly added required column: the value of the property on a freshly
    /// constructed entity (its initializer, e.g. <c>Source = "admin"</c>, <c>Resources = []</c>, a timestamp of now), else
    /// the type's default (<c>false</c>, <c>0</c>, empty string). Null for optional columns and JSON document containers.
    /// </summary>
    internal static string? Backfill(IModel model, string? schema, string table, string column)
    {
        var root = model.GetEntityTypes().FirstOrDefault(e => e.FindOwnership() is null && e.BaseType is null && e.GetTableName() == table && e.GetSchema() == schema);
        if (root is null) return null;
        var store = StoreObjectIdentifier.Table(table, schema);
        foreach (var type in root.GetDerivedTypesInclusive())
        foreach (var property in type.GetDeclaredProperties())
        {
            if (property.GetColumnName(store) != column) continue;
            if (property.IsColumnNullable(store) || property.IsShadowProperty() || property.PropertyInfo is not { } info) return null;
            object? value = null;
            if (!type.ClrType.IsAbstract && type.ClrType.GetConstructor(Type.EmptyTypes) is not null)
            {
                try
                {
                    value = info.GetValue(Activator.CreateInstance(type.ClrType));
                }
                catch (Exception ex) when (ex is TargetInvocationException or MemberAccessException)
                {
                    value = null;
                }
            }
            value ??= info.PropertyType == typeof(string) ? string.Empty
                : info.PropertyType.IsValueType ? Activator.CreateInstance(info.PropertyType) : null;
            if (value is null) return null;
            return property.GetRelationalTypeMapping().GenerateSqlLiteral(value);
        }
        return null;
    }

    /// <summary>Physical columns per own table: scalar properties (any type in a hierarchy) and JSON document containers.</summary>
    internal static IEnumerable<(string? Schema, string Table, List<(string Column, string StoreType)> Columns)> ModelColumns(IModel model, ISqlDialectProviders dialect)
    {
        foreach (var root in model.GetEntityTypes().Where(e => e.FindOwnership() is null && e.BaseType is null && e.GetTableName() is not null && !e.IsTableExcludedFromMigrations()))
        {
            var store = StoreObjectIdentifier.Table(root.GetTableName()!, root.GetSchema());
            var columns = new List<(string, string)>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var type in root.GetDerivedTypesInclusive())
            foreach (var property in type.GetDeclaredProperties())
            {
                if (property.GetColumnName(store) is not { } name || property.GetColumnType(store) is not { } storeType) continue;
                if (seen.Add(name)) columns.Add((name, storeType));
            }
            // Owned types stored as JSON documents (ToJson) map to one container column on the owner's table.
            foreach (var owned in model.GetEntityTypes().Where(e => e.IsMappedToJson() && e.FindOwnership()?.PrincipalEntityType == root))
            {
                if (owned.GetContainerColumnName() is not { } name) continue;
                if (seen.Add(name)) columns.Add((name, owned.GetContainerColumnType() ?? dialect.JsonDocumentStoreType));
            }
            yield return (root.GetSchema(), root.GetTableName()!, columns);
        }
    }

    /// <summary>Physical tables this context creates (excludes tables it only maps, such as the platform's shared tables).</summary>
    private static List<(string? Schema, string Table)> OwnTables(IModel model) =>
        model.GetEntityTypes()
            .Where(e => e.FindOwnership() is null && e.BaseType is null && e.GetTableName() is not null && !e.IsTableExcludedFromMigrations())
            .Select(e => (e.GetSchema(), e.GetTableName()!))
            .Distinct()
            .ToList();

    /// <summary>Unique indexes with a row filter that the engine can only express as functional indexes (Oracle, MySQL).</summary>
    internal static IEnumerable<string> FunctionalIndexes(IModel model, ISqlDialectProviders dialect, IReadOnlySet<(string?, string)>? onlyTables = null)
    {
        foreach (var entity in model.GetEntityTypes())
        {
            if (onlyTables is not null && !onlyTables.Contains((entity.GetSchema(), entity.GetTableName()!))) continue;
            if (entity.FindAnnotation(PortableModelBuilderExtensionsPersistence.FunctionalIndexAnnotation)?.Value is not string specs) continue;
            var table = entity.GetTableName()!;
            var schema = entity.GetSchema();
            var store = StoreObjectIdentifier.Table(table, schema);
            foreach (var spec in specs.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = spec.Split('|');
                var condition = new IndexConditionProviders(Enum.Parse<IndexConditionKindProviders>(parts[0]), Column(entity, parts[1], store));
                var columns = parts[2].Split(',').Select(p => Column(entity, p, store)).ToList();
                var name = "UX_" + table + "_" + string.Join("_", columns);
                if (name.Length > dialect.MaxIdentifierLength) name = name[..dialect.MaxIdentifierLength];
                // The table is created by the same call, so the physical names are already prefixed: pass them unmapped.
                yield return dialect.FunctionalUniqueIndex(name, schema, table, columns, condition);
            }
        }
    }

    private static string Column(IEntityType entity, string property, StoreObjectIdentifier store) =>
        entity.FindProperty(property)?.GetColumnName(store) ?? throw new InvalidOperationException($"{entity.DisplayName()}.{property} is not mapped.");
}
