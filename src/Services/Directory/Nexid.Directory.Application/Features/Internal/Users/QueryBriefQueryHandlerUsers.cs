using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.Users;

/// <summary>Handles <see cref="QueryBriefQueryUsers"/> (POST <c>/internal/users/brief</c>: Get brief user records).</summary>
public sealed class QueryBriefQueryHandlerUsers([FromKeyedServices(DataSourcesCqrs.Read)] IDirectoryDbContextAbstractions db) : IQueryHandlerCqrs<QueryBriefQueryUsers, IEnumerable<UserBriefDtoContracts>>
{
    public async Task<IEnumerable<UserBriefDtoContracts>> HandleAsync(QueryBriefQueryUsers query, CancellationToken ct)
    {
        var request = query.Request;
        return (await db.Users.AsNoTracking().Where(u => request.UserIds.Contains(u.Id)).ToListAsync(ct)).Select(u => u.ToBrief());
    }
}
