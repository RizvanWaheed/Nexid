using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>Handles <see cref="AddRoleCommandUsers"/> (POST <c>/api/admin/users/{id:guid}/roles</c>: Assign a role to user).</summary>
public sealed class AddRoleCommandHandlerUsers(ICurrentUserSecurity me, IDirectoryDbContextAbstractions db, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<AddRoleCommandUsers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(AddRoleCommandUsers command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        if (!await db.Users.AnyAsync(u => u.Id == id && u.Status == UserStatusDomain.Active, ct)) throw new NotFoundExceptionDomain("Active user");
        var role = await db.AppRoles.FirstOrDefaultAsync(r => r.Id == input.AppRoleId, ct) ?? throw new NotFoundExceptionDomain("Application role");
        if (await db.RoleAssignments.AnyAsync(a => a.UserId == id && a.AppRoleId == role.Id, ct)) throw new ConflictExceptionDomain("The role is already assigned.");
        var assignment = new RoleAssignment { AppRoleId = role.Id, UserId = id, GrantedBy = me.UserId, ExpiresAt = input.ExpiresAt };
        db.RoleAssignments.Add(assignment);
        audit.Enqueue(new AuditEntryAuditing("admin.role.assigned")
        {
            TargetType = "user", TargetId = id.ToString(), Data = new { role = role.Name, role.ApplicationId, input.ExpiresAt, role.Privileged },
        });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.Created($"/api/admin/users/{id}/roles/{assignment.Id}", new { assignment.Id });
    }
}
