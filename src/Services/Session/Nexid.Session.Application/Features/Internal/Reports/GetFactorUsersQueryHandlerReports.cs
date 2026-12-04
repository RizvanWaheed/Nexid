using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Session.Application.Abstractions;

namespace Nexid.Session.Application.Features.Internal.Reports;

/// <summary>Handles <see cref="GetFactorUsersQueryReports"/> (GET <c>/internal/reports/factor-users</c>: List factor users).</summary>
public sealed class GetFactorUsersQueryHandlerReports([FromKeyedServices(DataSourcesCqrs.Read)] ISessionDbContextAbstractions db) : IQueryHandlerCqrs<GetFactorUsersQueryReports, List<Guid>>
{
    public async Task<List<Guid>> HandleAsync(GetFactorUsersQueryReports query, CancellationToken ct)
    {
        var method = query.Method;
        return await db.UserFactors.Where(f => f.Method == method).Select(f => f.UserId).Distinct().ToListAsync(ct);
    }
}
