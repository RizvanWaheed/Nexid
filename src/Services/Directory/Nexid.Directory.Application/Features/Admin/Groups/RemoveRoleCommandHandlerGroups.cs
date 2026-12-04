using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>Handles <see cref="RemoveRoleCommandGroups"/> (DELETE <c>/api/admin/groups/{id:guid}/roles/{assignmentId:guid}</c>: Remove role from group).</summary>
public sealed class RemoveRoleCommandHandlerGroups(IDirectoryDbContextAbstractions db, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<RemoveRoleCommandGroups, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RemoveRoleCommandGroups command, CancellationToken ct)
    {
        var id = command.Id;
        var assignmentId = command.AssignmentId;
        var removed = await db.RoleAssignments.Where(a => a.Id == assignmentId && a.GroupId == id).ExecuteDeleteAsync(ct);
        if (removed == 0) throw new NotFoundExceptionDomain("Role assignment");
        await audit.RecordAsync(new AuditEntryAuditing("admin.role.unassigned") { TargetType = "group", TargetId = id.ToString(), Data = new { assignmentId } }, ct);
        return OutcomeCqrs.NoContent();
    }
}
