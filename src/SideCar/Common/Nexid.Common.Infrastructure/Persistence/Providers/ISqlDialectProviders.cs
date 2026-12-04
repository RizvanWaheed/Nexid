namespace Nexid.Common.Persistence.Providers;

/// <summary>
/// What differs between the supported engines: object naming (schemas vs. table prefixes), identifier limits,
/// partial indexes, JSON support and the few statements Nexid issues as raw SQL (existence checks, hardening DDL).
/// Everything else goes through EF Core LINQ and is translated by the provider.
/// </summary>
public interface ISqlDialectProviders
{
    DatabaseProvider Provider { get; }

    /// <summary>
    /// True for PostgreSQL and SQL Server: each service owns a schema. Oracle and MySQL map a "schema" to a user or a
    /// database, so Nexid keeps all services in one schema/database and prefixes tables instead (<c>directory_Users</c>).
    /// </summary>
    bool SupportsSchemas { get; }

    int MaxIdentifierLength { get; }

    /// <summary>Length given to indexed string columns that declare no maximum (index key size limits), or null for unlimited.</summary>
    int? MaxIndexedStringLength { get; }

    /// <summary>Owned types can be stored as JSON documents (<c>ToJson()</c>); otherwise a JSON value converter is used.</summary>
    bool SupportsJsonColumns { get; }

    /// <summary>Primitive collections (<c>List&lt;string&gt;</c>) are mapped natively; otherwise a JSON value converter is used.</summary>
    bool SupportsPrimitiveCollections { get; }

    /// <summary>Partial (filtered) indexes; otherwise an equivalent functional unique index is created after the tables.</summary>
    bool SupportsFilteredIndexes { get; }

    /// <summary>Store type for unbounded text that must not be truncated, when the provider's default string type is bounded (Oracle).</summary>
    string? LargeTextStoreType { get; }

    string Quote(string identifier);

    /// <summary>Physical (schema, table) of a logical (schema, table) pair under this dialect's naming rule.</summary>
    (string? Schema, string Table) MapTable(string? schema, string table);

    /// <summary>Schema-qualified, quoted table name for raw SQL.</summary>
    string QualifiedTable(string? schema, string table);

    /// <summary>Filter SQL of a partial index; null when <see cref="SupportsFilteredIndexes"/> is false.</summary>
    string? IndexFilter(IndexConditionProviders condition);

    /// <summary>DDL emulating a unique index with a filter (Oracle/MySQL functional indexes).</summary>
    string FunctionalUniqueIndex(string indexName, string? schema, string table, IReadOnlyList<string> columns, IndexConditionProviders condition);

    /// <summary>Check constraint "exactly one of the two columns is set".</summary>
    string ExactlyOneNotNull(string columnA, string columnB);

    /// <summary>Scalar query (column "Value", bigint) that counts a physical table; the parameters are referenced as {0}, {1}.</summary>
    (string Sql, object[] Parameters) CountTables(string? schema, string table);

    /// <summary>Scalar query (column "Value", text) listing the column names of a physical table; parameters as in <see cref="CountTables"/>.</summary>
    (string Sql, object[] Parameters) ListColumns(string? schema, string table);

    /// <summary>DDL adding a nullable column to an existing table (additive schema upgrade).</summary>
    string AddNullableColumn(string? schema, string table, string column, string storeType);

    /// <summary>Store type of an owned type kept as a JSON document when the model does not name one.</summary>
    string JsonDocumentStoreType { get; }

    /// <summary>Statements making a table append-only (rejecting UPDATE and DELETE) for the audit chain.</summary>
    IReadOnlyList<string> AppendOnlyTriggers(string? schema, string table);
}
