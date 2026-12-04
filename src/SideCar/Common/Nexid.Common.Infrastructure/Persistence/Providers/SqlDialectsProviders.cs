namespace Nexid.Common.Persistence.Providers;

public static class SqlDialectsProviders
{
    public static readonly ISqlDialectProviders PostgreSql = new PostgreSqlDialectProviders();
    public static readonly ISqlDialectProviders SqlServer = new SqlServerDialectProviders();
    public static readonly ISqlDialectProviders Oracle = new OracleDialectProviders();
    public static readonly ISqlDialectProviders MySql = new MySqlDialectProviders();

    public static ISqlDialectProviders For(DatabaseProvider provider) => provider switch
    {
        DatabaseProvider.PostgreSql => PostgreSql,
        DatabaseProvider.SqlServer => SqlServer,
        DatabaseProvider.Oracle => Oracle,
        DatabaseProvider.MySql => MySql,
        _ => throw new NotSupportedException($"Database provider {provider} is not supported."),
    };

    /// <summary>Dialect of a configured DbContext, from the EF Core provider assembly name (<c>Database.ProviderName</c>).</summary>
    public static ISqlDialectProviders ForProviderName(string? providerName) => providerName switch
    {
        "Npgsql.EntityFrameworkCore.PostgreSQL" => PostgreSql,
        "Microsoft.EntityFrameworkCore.SqlServer" => SqlServer,
        "Oracle.EntityFrameworkCore" => Oracle,
        "MySql.EntityFrameworkCore" => MySql,
        _ => throw new NotSupportedException($"EF Core provider '{providerName}' is not supported by Nexid."),
    };
}
