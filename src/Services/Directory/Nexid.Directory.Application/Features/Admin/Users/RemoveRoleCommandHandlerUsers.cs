using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>Handles <see cref="RemoveRoleCommandUsers"/> (DELETE <c>/api/admin/users/{id:guid}/roles/{assignmentId:guid}</c>: Remove a role from user).</summary>
public sealed class RemoveRoleCommandHandlerUsers(IDirectoryDbContextAbstractions db, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<RemoveRoleCommandUsers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RemoveRoleCommandUsers command, CancellationToken ct)
    {
        var id = command.Id;
        var assignmentId = command.AssignmentId;
        var assignment = await db.RoleAssignments.Include(a => a.AppRole).FirstOrDefaultAsync(a => a.Id == assignmentId && a.UserId == id, ct)
                         ?? throw new NotFoundExceptionDomain("Role assignment");
        db.RoleAssignments.Remove(assignment);
        audit.Enqueue(new AuditEntryAuditing("admin.role.unassigned") { TargetType = "user", TargetId = id.ToString(), Data = new { role = assignment.AppRole!.Name } });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.NoContent();
    }
}
