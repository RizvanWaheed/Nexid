using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>Handles <see cref="RemoveMemberCommandGroups"/> (DELETE <c>/api/admin/groups/{id:guid}/members/{userId:guid}</c>: Remove member from group).</summary>
public sealed class RemoveMemberCommandHandlerGroups(IDirectoryDbContextAbstractions db, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<RemoveMemberCommandGroups, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RemoveMemberCommandGroups command, CancellationToken ct)
    {
        var id = command.Id;
        var userId = command.UserId;
        var removed = await db.GroupMemberships.Where(m => m.GroupId == id && m.UserId == userId && m.Source != AssignmentSourceDomain.Directory).ExecuteDeleteAsync(ct);
        if (removed == 0) throw new NotFoundExceptionDomain("Membership");
        await audit.RecordAsync(new AuditEntryAuditing("admin.group.member_removed") { TargetType = "group", TargetId = id.ToString(), Data = new { userId } }, ct);
        return OutcomeCqrs.NoContent();
    }
}
