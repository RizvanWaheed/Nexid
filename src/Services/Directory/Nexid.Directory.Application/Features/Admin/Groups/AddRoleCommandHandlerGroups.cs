using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>Handles <see cref="AddRoleCommandGroups"/> (POST <c>/api/admin/groups/{id:guid}/roles</c>: Add role to group).</summary>
public sealed class AddRoleCommandHandlerGroups(ICurrentUserSecurity me, IDirectoryDbContextAbstractions db, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<AddRoleCommandGroups, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(AddRoleCommandGroups command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        if (!await db.Groups.AnyAsync(x => x.Id == id, ct)) throw new NotFoundExceptionDomain("Group");
        var role = await db.AppRoles.FirstOrDefaultAsync(r => r.Id == input.AppRoleId, ct) ?? throw new NotFoundExceptionDomain("Application role");
        if (await db.RoleAssignments.AnyAsync(a => a.GroupId == id && a.AppRoleId == role.Id, ct)) throw new ConflictExceptionDomain("Already assigned.");
        var assignment = new RoleAssignment { AppRoleId = role.Id, GroupId = id, GrantedBy = me.UserId };
        db.RoleAssignments.Add(assignment);
        audit.Enqueue(new AuditEntryAuditing("admin.role.assigned") { TargetType = "group", TargetId = id.ToString(), Data = new { role = role.Name, role.ApplicationId } });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.Created($"/api/admin/groups/{id}/roles/{assignment.Id}", new { assignment.Id });
    }
}
