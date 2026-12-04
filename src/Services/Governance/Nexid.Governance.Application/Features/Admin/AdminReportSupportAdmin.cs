using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;

namespace Nexid.Governance.Application.Features.Admin;

/// <summary>Compliance reports (JSON or CSV). CSV exports are audited.</summary>
public static class AdminReportSupportAdmin
{
    public static async Task<OutcomeCqrs> Report<T>(string? format, string name, List<T> rows, IAuditPublisherAuditing audit, CancellationToken ct)
    {
        if (!string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase)) return OutcomeCqrs.Ok(rows);
        await audit.RecordAsync(new AuditEntryAuditing("admin.report.exported") { Data = new { report = name, rows = rows.Count } }, ct);
        return OutcomeCqrs.Csv(rows, $"{name}-{DateTime.UtcNow:yyyyMMdd}.csv");
    }
}
