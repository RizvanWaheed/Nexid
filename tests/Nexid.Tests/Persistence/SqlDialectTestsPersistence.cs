using Nexid.Common.Persistence.Providers;

namespace Nexid.Tests.Persistence;

public sealed class SqlDialectTestsPersistence
{
    public static TheoryData<DatabaseProvider> Providers() =>
        new(DatabaseProvider.PostgreSql, DatabaseProvider.SqlServer, DatabaseProvider.Oracle, DatabaseProvider.MySql);

    [Theory]
    [InlineData(DatabaseProvider.PostgreSql, "directory", "Users")]
    [InlineData(DatabaseProvider.SqlServer, "directory", "Users")]
    [InlineData(DatabaseProvider.Oracle, null, "directory_Users")]
    [InlineData(DatabaseProvider.MySql, null, "directory_Users")]
    public void Service_tables_use_a_schema_or_a_prefix(DatabaseProvider provider, string? schema, string table)
    {
        Assert.Equal((schema, table), SqlDialectsProviders.For(provider).MapTable("directory", "Users"));
    }

    [Theory]
    [InlineData(DatabaseProvider.PostgreSql, "\"bus\".\"events\"")]
    [InlineData(DatabaseProvider.SqlServer, "[bus].[events]")]
    [InlineData(DatabaseProvider.Oracle, "\"bus_events\"")]
    [InlineData(DatabaseProvider.MySql, "`bus_events`")]
    public void Raw_sql_table_names_are_quoted_for_the_engine(DatabaseProvider provider, string expected)
    {
        Assert.Equal(expected, SqlDialectsProviders.For(provider).QualifiedTable("bus", "events"));
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void Prefixed_names_respect_the_identifier_limit(DatabaseProvider provider)
    {
        var dialect = SqlDialectsProviders.For(provider);
        var (_, table) = dialect.MapTable(new string('s', 40), new string('t', 120));
        Assert.True(table.Length <= dialect.MaxIdentifierLength);
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void Table_existence_query_binds_every_placeholder(DatabaseProvider provider)
    {
        var (sql, parameters) = SqlDialectsProviders.For(provider).CountTables("audit", "AuditEvents");
        for (var i = 0; i < parameters.Length; i++) Assert.Contains("{" + i + "}", sql);
        Assert.DoesNotContain("{" + parameters.Length + "}", sql);
        Assert.Contains("Value", sql);
    }

    [Fact]
    public void Filtered_unique_indexes_fall_back_to_functional_indexes_where_unsupported()
    {
        Assert.Equal("\"ProtocolKey\" IS NOT NULL", SqlDialectsProviders.PostgreSql.IndexFilter(IndexConditionProviders.NotNull("ProtocolKey")));
        Assert.Equal("[IsActive] = CAST(1 AS bit)", SqlDialectsProviders.SqlServer.IndexFilter(IndexConditionProviders.IsTrue("IsActive")));
        Assert.False(SqlDialectsProviders.Oracle.SupportsFilteredIndexes);

        var oracle = SqlDialectsProviders.Oracle.FunctionalUniqueIndex("UX_saml_SigningKeys_TenantId", null, "saml_SigningKeys", ["TenantId"], IndexConditionProviders.IsTrue("IsActive"));
        Assert.Equal("CREATE UNIQUE INDEX \"UX_saml_SigningKeys_TenantId\" ON \"saml_SigningKeys\" ((CASE WHEN \"IsActive\" = 1 THEN \"TenantId\" END))", oracle);
        var mysql = SqlDialectsProviders.MySql.FunctionalUniqueIndex("UX_t", null, "t", ["TenantId"], IndexConditionProviders.IsTrue("IsActive"));
        Assert.StartsWith("CREATE UNIQUE INDEX `UX_t` ON `t` (((CASE WHEN `IsActive` = 1 THEN `TenantId` END)))", mysql);
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void Audit_chain_is_append_only_on_every_engine(DatabaseProvider provider)
    {
        var statements = SqlDialectsProviders.For(provider).AppendOnlyTriggers("audit", "AuditEvents");
        Assert.NotEmpty(statements);
        Assert.Contains(statements, s => s.Contains("DELETE", StringComparison.OrdinalIgnoreCase) && s.Contains("TRIGGER", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("Npgsql.EntityFrameworkCore.PostgreSQL", DatabaseProvider.PostgreSql)]
    [InlineData("Microsoft.EntityFrameworkCore.SqlServer", DatabaseProvider.SqlServer)]
    [InlineData("Oracle.EntityFrameworkCore", DatabaseProvider.Oracle)]
    [InlineData("MySql.EntityFrameworkCore", DatabaseProvider.MySql)]
    public void Dialect_is_resolved_from_the_ef_provider(string providerName, DatabaseProvider expected)
    {
        Assert.Equal(expected, SqlDialectsProviders.ForProviderName(providerName).Provider);
    }
}
