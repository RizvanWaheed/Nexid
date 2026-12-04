using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Session.Application.Abstractions;

namespace Nexid.Session.Application.Features.Internal.Reports;

/// <summary>Handles <see cref="GetMfaUsersQueryReports"/> (GET <c>/internal/reports/mfa-users</c>: List MFA users).</summary>
public sealed class GetMfaUsersQueryHandlerReports([FromKeyedServices(DataSourcesCqrs.Read)] ISessionDbContextAbstractions db) : IQueryHandlerCqrs<GetMfaUsersQueryReports, List<Guid>>
{
    public async Task<List<Guid>> HandleAsync(GetMfaUsersQueryReports query, CancellationToken ct)
    {
        return await db.UserFactors.Select(f => f.UserId).Distinct().ToListAsync(ct);
    }
}
