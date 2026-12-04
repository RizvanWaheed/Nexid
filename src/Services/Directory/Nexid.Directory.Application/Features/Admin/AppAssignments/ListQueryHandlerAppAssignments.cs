using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.AppAssignments;

/// <summary>Handles <see cref="ListQueryAppAssignments"/> (GET <c>/api/admin/apps/{appId:guid}/assignments</c>: List assignments of application).</summary>
public sealed class ListQueryHandlerAppAssignments([FromKeyedServices(DataSourcesCqrs.Read)] IDirectoryDbContextAbstractions db) : IQueryHandlerCqrs<ListQueryAppAssignments, List<AssignmentViewContracts>>
{
    public async Task<List<AssignmentViewContracts>> HandleAsync(ListQueryAppAssignments query, CancellationToken ct)
    {
        var appId = query.AppId;
        return await db.RoleAssignments.AsNoTracking().Where(a => a.AppRole!.ApplicationId == appId)
                .Select(a => new AssignmentViewContracts(a.Id, a.AppRole!.Name, a.UserId, a.GroupId,
                    db.Users.Where(u => u.Id == a.UserId).Select(u => u.DisplayName ?? u.UserName).FirstOrDefault(),
                    db.Groups.Where(x => x.Id == a.GroupId).Select(x => x.Name).FirstOrDefault(),
                    a.Source, a.GrantedAt, a.ExpiresAt))
                .OrderBy(a => a.Role).ToListAsync(ct);
    }
}
