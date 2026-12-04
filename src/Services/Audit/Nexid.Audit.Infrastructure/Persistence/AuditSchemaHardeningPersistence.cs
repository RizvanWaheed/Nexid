using Microsoft.EntityFrameworkCore;
using Nexid.Audit.Domain;
using Nexid.Common.Persistence.Providers;

namespace Nexid.Audit.Infrastructure.Persistence;

/// <summary>
/// Database-level immutability of the audit chain, applied at every start (idempotent): UPDATE and DELETE on the
/// AuditEvents table are rejected by a trigger on every engine. On SQL Server, also deny ALTER/TRUNCATE to the
/// application login (triggers cannot intercept TRUNCATE there).
/// </summary>
public static class AuditSchemaHardeningPersistence
{
    public static IEnumerable<string> Statements(ISqlDialectProviders dialect, AuditDbContextPersistence db)
    {
        var entity = db.Model.FindEntityType(typeof(AuditEvent))!;
        return dialect.AppendOnlyTriggers(entity.GetSchema(), entity.GetTableName()!);
    }
}
