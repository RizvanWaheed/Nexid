namespace Nexid.Common.Persistence.Providers;

/// <summary>MySQL 8.0.16 or later (functional key parts and enforced CHECK constraints), InnoDB, utf8mb4.</summary>
public sealed class MySqlDialectProviders : SqlDialectProviders
{
    public override DatabaseProvider Provider => DatabaseProvider.MySql;
    public override bool SupportsSchemas => false;
    public override int MaxIdentifierLength => 64;
    public override int? MaxIndexedStringLength => 255;   // utf8mb4: 255 × 4 bytes; composite keys stay under 3072 bytes
    public override bool SupportsJsonColumns => false;
    public override bool SupportsPrimitiveCollections => false;
    public override bool SupportsFilteredIndexes => false;

    public override string Quote(string identifier) => "`" + identifier.Replace("`", "``", StringComparison.Ordinal) + "`";

    public override (string Sql, object[] Parameters) CountTables(string? schema, string table) =>
        ("SELECT COUNT(*) AS Value FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name = {0}", [MapTable(schema, table).Table]);

    public override string JsonDocumentStoreType => "longtext";

    public override (string Sql, object[] Parameters) ListColumns(string? schema, string table) =>
        ("SELECT column_name AS Value FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = {0}", [MapTable(schema, table).Table]);

    public override string FunctionalUniqueIndex(string indexName, string? schema, string table, IReadOnlyList<string> columns, IndexConditionProviders condition)
    {
        // A MySQL UNIQUE index already admits any number of NULLs, so a NOT NULL filter needs no emulation when the
        // filtered column is itself a key part; otherwise use functional key parts (8.0.13+).
        var when = condition.Kind == IndexConditionKindProviders.NotNull ? $"{Quote(condition.Column)} IS NOT NULL" : $"{Quote(condition.Column)} = 1";
        var keys = string.Join(", ", columns.Select(c => $"((CASE WHEN {when} THEN {Quote(c)} END))"));
        return $"CREATE UNIQUE INDEX {Quote(indexName)} ON {QualifiedTable(schema, table)} ({keys})";
    }

    public override IReadOnlyList<string> AppendOnlyTriggers(string? schema, string table)
    {
        var qualified = QualifiedTable(schema, table);
        var name = MapTable(schema, table).Table;
        string Trigger(string op) => Quote(Truncate($"trg_ao_{op}_" + name));
        return
        [
            $"DROP TRIGGER IF EXISTS {Trigger("u")}",
            $"CREATE TRIGGER {Trigger("u")} BEFORE UPDATE ON {qualified} FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = '{name} is append-only'",
            $"DROP TRIGGER IF EXISTS {Trigger("d")}",
            $"CREATE TRIGGER {Trigger("d")} BEFORE DELETE ON {qualified} FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = '{name} is append-only'",
        ];
    }
}
