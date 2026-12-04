using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Abstractions;
using Nexid.Auth.SharedKernel;

namespace Nexid.Privacy.Application.Features.Internal.Reports;

/// <summary>Handles <see cref="GetDsarCountsQueryReports"/> (GET <c>/internal/reports/dsar-counts</c>: List DSAR counts).</summary>
public sealed class GetDsarCountsQueryHandlerReports([FromKeyedServices(DataSourcesCqrs.Read)] IPrivacyDbContextAbstractions db, TimeProvider time) : IQueryHandlerCqrs<GetDsarCountsQueryReports, DsarCountsDtoContracts>
{
    public async Task<DsarCountsDtoContracts> HandleAsync(GetDsarCountsQueryReports query, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var open = db.Requests.Where(r => r.Status == DsarStatusDomain.Received || r.Status == DsarStatusDomain.InProgress);
        return new DsarCountsDtoContracts(await open.CountAsync(ct), await open.CountAsync(r => r.DueAt < now, ct));
    }
}
