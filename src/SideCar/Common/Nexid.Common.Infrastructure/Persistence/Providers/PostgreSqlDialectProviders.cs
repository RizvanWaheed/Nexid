namespace Nexid.Common.Persistence.Providers;

public sealed class PostgreSqlDialectProviders : SqlDialectProviders
{
    public override DatabaseProvider Provider => DatabaseProvider.PostgreSql;
    public override bool SupportsSchemas => true;
    public override int MaxIdentifierLength => 63;
    public override int? MaxIndexedStringLength => null;
    public override bool SupportsJsonColumns => true;
    public override bool SupportsPrimitiveCollections => true;
    public override bool SupportsFilteredIndexes => true;
    protected override string TrueLiteral => "TRUE";

    public override (string Sql, object[] Parameters) CountTables(string? schema, string table)
    {
        var (s, t) = MapTable(schema, table);
        return ("SELECT COUNT(*) AS \"Value\" FROM information_schema.tables WHERE table_schema = {0} AND table_name = {1}", [s ?? "public", t]);
    }

    public override string JsonDocumentStoreType => "jsonb";

    public override (string Sql, object[] Parameters) ListColumns(string? schema, string table)
    {
        var (s, t) = MapTable(schema, table);
        return ("SELECT column_name::text AS \"Value\" FROM information_schema.columns WHERE table_schema = {0} AND table_name = {1}", [s ?? "public", t]);
    }

    public override IReadOnlyList<string> AppendOnlyTriggers(string? schema, string table)
    {
        var qualified = QualifiedTable(schema, table);
        var fn = $"{Quote(schema ?? "public")}.nexid_append_only";
        return
        [
            $"""
            CREATE OR REPLACE FUNCTION {fn}() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                RAISE EXCEPTION '% is append-only (attempted %)', TG_TABLE_NAME, TG_OP USING ERRCODE = 'insufficient_privilege';
            END;
            $$
            """,
            $"DROP TRIGGER IF EXISTS trg_nexid_append_only ON {qualified}",
            $"CREATE TRIGGER trg_nexid_append_only BEFORE UPDATE OR DELETE ON {qualified} FOR EACH ROW EXECUTE FUNCTION {fn}()",
            $"DROP TRIGGER IF EXISTS trg_nexid_no_truncate ON {qualified}",
            $"CREATE TRIGGER trg_nexid_no_truncate BEFORE TRUNCATE ON {qualified} FOR EACH STATEMENT EXECUTE FUNCTION {fn}()",
        ];
    }
}
