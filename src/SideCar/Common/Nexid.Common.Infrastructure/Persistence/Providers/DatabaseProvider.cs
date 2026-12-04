namespace Nexid.Common.Persistence.Providers;

/// <summary>Relational engines supported by every microservice (selected with <c>Database:Provider</c>).</summary>
public enum DatabaseProvider
{
    PostgreSql,
    SqlServer,
    Oracle,
    MySql,
}
