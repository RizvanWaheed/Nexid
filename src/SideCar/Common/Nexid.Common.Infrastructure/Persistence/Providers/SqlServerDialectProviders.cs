namespace Nexid.Common.Persistence.Providers;

public sealed class SqlServerDialectProviders : SqlDialectProviders
{
    public override DatabaseProvider Provider => DatabaseProvider.SqlServer;
    public override bool SupportsSchemas => true;
    public override int MaxIdentifierLength => 128;
    public override int? MaxIndexedStringLength => 450;   // 900-byte clustered key limit for nvarchar
    public override bool SupportsJsonColumns => true;
    public override bool SupportsPrimitiveCollections => true;
    public override bool SupportsFilteredIndexes => true;

    /// <summary>EF Core must know about triggers on SQL Server tables (it then avoids OUTPUT without INTO).</summary>
    public static string AppendOnlyTriggerName(string table) => "trg_nexid_append_only_" + table;

    public override string Quote(string identifier) => "[" + identifier.Replace("]", "]]", StringComparison.Ordinal) + "]";

    public override string? IndexFilter(IndexConditionProviders condition) => condition.Kind switch
    {
        IndexConditionKindProviders.NotNull => $"{Quote(condition.Column)} IS NOT NULL",
        _ => $"{Quote(condition.Column)} = CAST(1 AS bit)",
    };

    public override (string Sql, object[] Parameters) CountTables(string? schema, string table)
    {
        var (s, t) = MapTable(schema, table);
        return ("SELECT COUNT_BIG(*) AS [Value] FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = {0} AND TABLE_NAME = {1}", [s ?? "dbo", t]);
    }

    public override string JsonDocumentStoreType => "nvarchar(max)";

    public override (string Sql, object[] Parameters) ListColumns(string? schema, string table)
    {
        var (s, t) = MapTable(schema, table);
        return ("SELECT COLUMN_NAME AS [Value] FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = {0} AND TABLE_NAME = {1}", [s ?? "dbo", t]);
    }

    public override IReadOnlyList<string> AppendOnlyTriggers(string? schema, string table)
    {
        var qualified = QualifiedTable(schema, table);
        var trigger = (schema is null ? "" : Quote(schema) + ".") + Quote(AppendOnlyTriggerName(table));
        // TRUNCATE cannot be trapped by a trigger on SQL Server: deny ALTER on the table to the application login instead.
        return
        [
            $"""
            CREATE OR ALTER TRIGGER {trigger} ON {qualified} INSTEAD OF UPDATE, DELETE AS
            BEGIN
                THROW 51000, '{table} is append-only.', 1;
            END
            """,
        ];
    }
}
