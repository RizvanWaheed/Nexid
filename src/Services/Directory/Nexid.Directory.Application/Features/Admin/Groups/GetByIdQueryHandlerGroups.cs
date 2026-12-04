using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.Contracts;
using Nexid.Directory.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>Handles <see cref="GetByIdQueryGroups"/> (GET <c>/api/admin/groups/{id:guid}</c>: Get group).</summary>
public sealed class GetByIdQueryHandlerGroups([FromKeyedServices(DataSourcesCqrs.Read)] IDirectoryDbContextAbstractions db) : IQueryHandlerCqrs<GetByIdQueryGroups, GroupDetailViewContracts>
{
    public async Task<GroupDetailViewContracts> HandleAsync(GetByIdQueryGroups query, CancellationToken ct)
    {
        var id = query.Id;
        var group = await db.Groups.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundExceptionDomain("Group");
        var members = await db.GroupMemberships.AsNoTracking().Where(m => m.GroupId == id)
            .Select(m => new GroupMemberViewContracts(m.UserId, m.User!.UserName, m.User.DisplayName, m.User.Status, m.Source, m.AddedAt, m.ExpiresAt))
            .OrderBy(m => m.UserName).ToListAsync(ct);
        var apps = await db.Applications.AsNoTracking().ToDictionaryAsync(a => a.Id, a => a.DisplayName, ct);
        var roles = (await db.RoleAssignments.AsNoTracking().Include(a => a.AppRole).Where(a => a.GroupId == id).ToListAsync(ct))
            .Select(a => new GroupRoleViewContracts(a.Id, a.AppRoleId, a.AppRole!.Name, apps.GetValueOrDefault(a.AppRole.ApplicationId) ?? "?", a.GrantedAt)).ToList();
        return new GroupDetailViewContracts(group.Id, group.Name, group.Description, group.Source, group.ExternalId, group.Requestable, group.OwnerUserId, members, roles);
    }
}
