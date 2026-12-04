namespace Nexid.Common.Persistence.Providers;

/// <summary>Shared behaviour of the dialects; engines override what differs.</summary>
public abstract class SqlDialectProviders : ISqlDialectProviders
{
    public abstract DatabaseProvider Provider { get; }
    public abstract bool SupportsSchemas { get; }
    public abstract int MaxIdentifierLength { get; }
    public abstract int? MaxIndexedStringLength { get; }
    public abstract bool SupportsJsonColumns { get; }
    public abstract bool SupportsPrimitiveCollections { get; }
    public abstract bool SupportsFilteredIndexes { get; }
    public virtual string? LargeTextStoreType => null;
    public abstract (string Sql, object[] Parameters) CountTables(string? schema, string table);
    public abstract (string Sql, object[] Parameters) ListColumns(string? schema, string table);
    public abstract string JsonDocumentStoreType { get; }

    // ALTER TABLE … ADD <column> <type> NULL is accepted as written by SQL Server, PostgreSQL, MySQL and Oracle.
    public virtual string AddNullableColumn(string? schema, string table, string column, string storeType) =>
        $"ALTER TABLE {QualifiedTable(schema, table)} ADD {Quote(column)} {storeType} NULL";

    protected string Truncate(string identifier) => identifier.Length <= MaxIdentifierLength ? identifier : identifier[..MaxIdentifierLength];

    public virtual string Quote(string identifier) => "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";

    public (string? Schema, string Table) MapTable(string? schema, string table)
    {
        if (SupportsSchemas || string.IsNullOrEmpty(schema)) return (schema, table);
        var name = schema + "_" + table;
        return (null, name.Length <= MaxIdentifierLength ? name : name[..MaxIdentifierLength]);
    }

    public string QualifiedTable(string? schema, string table)
    {
        var (s, t) = MapTable(schema, table);
        return s is null ? Quote(t) : Quote(s) + "." + Quote(t);
    }

    public virtual string? IndexFilter(IndexConditionProviders condition) => condition.Kind switch
    {
        IndexConditionKindProviders.NotNull => $"{Quote(condition.Column)} IS NOT NULL",
        _ => Quote(condition.Column),
    };

    public virtual string FunctionalUniqueIndex(string indexName, string? schema, string table, IReadOnlyList<string> columns, IndexConditionProviders condition)
    {
        var when = condition.Kind == IndexConditionKindProviders.NotNull ? $"{Quote(condition.Column)} IS NOT NULL" : $"{Quote(condition.Column)} = {TrueLiteral}";
        var keys = string.Join(", ", columns.Select(c => $"(CASE WHEN {when} THEN {Quote(c)} END)"));
        return $"CREATE UNIQUE INDEX {Quote(indexName)} ON {QualifiedTable(schema, table)} ({keys})";
    }

    protected virtual string TrueLiteral => "1";

    public virtual string ExactlyOneNotNull(string columnA, string columnB)
    {
        var (a, b) = (Quote(columnA), Quote(columnB));
        return $"({a} IS NULL AND {b} IS NOT NULL) OR ({a} IS NOT NULL AND {b} IS NULL)";
    }

    public abstract IReadOnlyList<string> AppendOnlyTriggers(string? schema, string table);
}
