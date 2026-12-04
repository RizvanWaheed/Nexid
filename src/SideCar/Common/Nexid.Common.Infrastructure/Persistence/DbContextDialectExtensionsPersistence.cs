using Microsoft.EntityFrameworkCore;
using Nexid.Common.Persistence.Providers;

namespace Nexid.Common.Persistence;

public static class DbContextDialectExtensionsPersistence
{
    /// <summary>SQL dialect of the provider this context is configured with.</summary>
    public static ISqlDialectProviders Dialect(this DbContext db) => SqlDialectsProviders.ForProviderName(db.Database.ProviderName);

    /// <summary>True when the physical table exists (schema-aware, prefix-aware).</summary>
    public static async Task<bool> TableExistsAsync(this DbContext db, string? schema, string table, CancellationToken ct)
    {
        var (sql, parameters) = db.Dialect().CountTables(schema, table);
        return (await db.Database.SqlQueryRaw<long>(sql, parameters).ToListAsync(ct)).FirstOrDefault() > 0;
    }

    /// <summary>Column names of the physical table (case-insensitive set).</summary>
    public static async Task<HashSet<string>> ColumnNamesAsync(this DbContext db, string? schema, string table, CancellationToken ct)
    {
        var (sql, parameters) = db.Dialect().ListColumns(schema, table);
        return new HashSet<string>(await db.Database.SqlQueryRaw<string>(sql, parameters).ToListAsync(ct), StringComparer.OrdinalIgnoreCase);
    }
}
