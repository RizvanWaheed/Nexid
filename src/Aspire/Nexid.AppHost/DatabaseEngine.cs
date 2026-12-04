namespace Nexid.AppHost;

/// <summary>The engine selected with <c>Nexid:Database</c>, mapped to the services' <c>Database:Provider</c>.</summary>
internal sealed record DatabaseEngine(string Provider, int StartupConnectAttempts)
{
    public static readonly DatabaseEngine PostgreSql = new("PostgreSql", 60);
    public static readonly DatabaseEngine SqlServer = new("SqlServer", 90);
    // Oracle Free initialises its PDB on first start (2–4 minutes); services keep retrying meanwhile.
    public static readonly DatabaseEngine Oracle = new("Oracle", 180);
    public static readonly DatabaseEngine MySql = new("MySql", 90);

    public static DatabaseEngine Parse(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        null or "" or "postgresql" or "postgres" or "pg" => PostgreSql,
        "sqlserver" or "mssql" => SqlServer,
        "oracle" => Oracle,
        "mysql" => MySql,
        _ => throw new InvalidOperationException($"Nexid:Database '{value}' is not supported. Use PostgreSql, SqlServer, Oracle or MySql."),
    };
}
