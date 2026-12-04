using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>Handles <see cref="ListQueryUsers"/> (GET <c>/api/admin/users</c>: List users).</summary>
public sealed class ListQueryHandlerUsers([FromKeyedServices(DataSourcesCqrs.Read)] IDirectoryDbContextAbstractions db) : IQueryHandlerCqrs<ListQueryUsers, PagedContracts<UserListItemContracts>>
{
    public async Task<PagedContracts<UserListItemContracts>> HandleAsync(ListQueryUsers request, CancellationToken ct)
    {
        var search = request.Search;
        var status = request.Status;
        var adminRole = request.AdminRole;
        var page = request.Page;
        var pageSize = request.PageSize;
        var size = Math.Clamp(pageSize ?? 25, 1, 200);
        var p = Math.Max(1, page ?? 1);
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            query = query.Where(u => EF.Functions.Like(u.UserName.ToLower(), term.ToLower()) || EF.Functions.Like((u.Email ?? "").ToLower(), term.ToLower())
                                     || EF.Functions.Like((u.DisplayName ?? "").ToLower(), term.ToLower()) || EF.Functions.Like((u.Department ?? "").ToLower(), term.ToLower()));
        }
        if (status is not null) query = query.Where(u => u.Status == status);
        if (adminRole is not null) query = query.Where(u => u.AdminRole == adminRole);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(u => u.UserName).Skip((p - 1) * size).Take(size)
            .Select(u => new UserListItemContracts(u.Id, u.UserName, u.Email, u.DisplayName, u.Department, u.Status, u.Source, u.AdminRole, u.LastLoginAt, u.CreatedAt))
            .ToListAsync(ct);
        return new PagedContracts<UserListItemContracts>(items, total, p, size);
    }
}
