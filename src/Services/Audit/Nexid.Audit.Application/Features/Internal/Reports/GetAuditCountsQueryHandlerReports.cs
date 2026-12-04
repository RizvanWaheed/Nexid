using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Audit.Application.Abstractions;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;

namespace Nexid.Audit.Application.Features.Internal.Reports;

/// <summary>Handles <see cref="GetAuditCountsQueryReports"/> (GET <c>/internal/reports/audit-counts</c>: List audit counts).</summary>
public sealed class GetAuditCountsQueryHandlerReports([FromKeyedServices(DataSourcesCqrs.Read)] IAuditDbContextAbstractions db, TimeProvider time) : IQueryHandlerCqrs<GetAuditCountsQueryReports, AuditCountsDtoContracts>
{
    public async Task<AuditCountsDtoContracts> HandleAsync(GetAuditCountsQueryReports query, CancellationToken ct)
    {
        var since = time.GetUtcNow().AddHours(-24);
        return new AuditCountsDtoContracts(
            await db.WebhookDeliveries.CountAsync(d => d.Status == DeliveryStatusDomain.Failed, ct),
            await db.AuditEvents.CountAsync(e => e.EventType == "user.login.failed" && e.Timestamp >= since, ct));
    }
}
