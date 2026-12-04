using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>Handles <see cref="DeleteCommandGroups"/> (DELETE <c>/api/admin/groups/{id:guid}</c>: Delete group).</summary>
public sealed class DeleteCommandHandlerGroups(IDirectoryDbContextAbstractions db, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<DeleteCommandGroups, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteCommandGroups command, CancellationToken ct)
    {
        var id = command.Id;
        var group = await db.Groups.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundExceptionDomain("Group");
        await db.RoleAssignments.Where(a => a.GroupId == id).ExecuteDeleteAsync(ct);
        db.Groups.Remove(group);
        audit.Enqueue(new AuditEntryAuditing("admin.group.deleted") { TargetType = "group", TargetId = id.ToString(), Data = new { group.Name } });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.NoContent();
    }
}
