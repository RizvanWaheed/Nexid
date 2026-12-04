using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;

namespace Nexid.Directory.Application.Features.Internal.Reports;

/// <summary>Handles <see cref="GetUsersQueryReports"/> (GET <c>/internal/reports/users</c>: Users report data).</summary>
public sealed class GetUsersQueryHandlerReports([FromKeyedServices(DataSourcesCqrs.Read)] IDirectoryDbContextAbstractions db) : IQueryHandlerCqrs<GetUsersQueryReports, IEnumerable<UserReportRowContracts>>
{
    public async Task<IEnumerable<UserReportRowContracts>> HandleAsync(GetUsersQueryReports query, CancellationToken ct)
    {
        return (await db.Users.AsNoTracking().OrderBy(u => u.UserName).Take(50_000).ToListAsync(ct))
                .Select(u => new UserReportRowContracts(u.Id, u.UserName, u.Email, u.ResolveDisplayName(), u.Status, u.Source, u.AdminRole, u.LastLoginAt, u.CreatedAt));
    }
}
