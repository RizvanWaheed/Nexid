namespace Nexid.Common.Persistence.Providers;

/// <summary>Oracle Database 19c or later (identifiers up to 128 bytes require compatibility 12.2+).</summary>
public sealed class OracleDialectProviders : SqlDialectProviders
{
    public override DatabaseProvider Provider => DatabaseProvider.Oracle;
    public override bool SupportsSchemas => false;
    public override int MaxIdentifierLength => 128;
    public override int? MaxIndexedStringLength => 450;
    public override bool SupportsJsonColumns => true;
    public override bool SupportsPrimitiveCollections => false;
    public override bool SupportsFilteredIndexes => false;
    public override string? LargeTextStoreType => "NCLOB";

    /// <summary>Oracle has no boolean column type before 23ai; EF Core stores bool as NUMBER(1).</summary>
    protected override string TrueLiteral => "1";

    /// <summary>Tables are created with quoted (case-preserving) names by EF Core, so user_tables holds them verbatim.</summary>
    public override (string Sql, object[] Parameters) CountTables(string? schema, string table) =>
        ("SELECT COUNT(*) AS \"Value\" FROM user_tables WHERE table_name = {0}", [MapTable(schema, table).Table]);

    public override string JsonDocumentStoreType => "NCLOB";

    public override (string Sql, object[] Parameters) ListColumns(string? schema, string table) =>
        ("SELECT column_name AS \"Value\" FROM user_tab_columns WHERE table_name = {0}", [MapTable(schema, table).Table]);

    public override IReadOnlyList<string> AppendOnlyTriggers(string? schema, string table)
    {
        var qualified = QualifiedTable(schema, table);
        var name = MapTable(schema, table).Table;
        var trigger = Quote(Truncate("trg_nexid_ao_" + name));
        return
        [
            $"""
            CREATE OR REPLACE TRIGGER {trigger}
            BEFORE UPDATE OR DELETE ON {qualified}
            FOR EACH ROW
            BEGIN
                RAISE_APPLICATION_ERROR(-20001, '{name} is append-only');
            END;
            """,
        ];
    }
}
