using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.Contracts;
using Nexid.Directory.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>Handles <see cref="AddMemberCommandGroups"/> (POST <c>/api/admin/groups/{id:guid}/members</c>: Add member to group).</summary>
public sealed class AddMemberCommandHandlerGroups(IDirectoryDbContextAbstractions db, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<AddMemberCommandGroups, AddedCountResponseContracts>
{
    public async Task<AddedCountResponseContracts> HandleAsync(AddMemberCommandGroups command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        var group = await db.Groups.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundExceptionDomain("Group");
        if (group.Source == IdentitySourceDomain.Ldap) throw new ConflictExceptionDomain("Directory-synchronised groups are managed in the directory.");
        var valid = await db.Users.Where(u => input.UserIds.Contains(u.Id) && u.Status == UserStatusDomain.Active).Select(u => u.Id).ToListAsync(ct);
        var existing = await db.GroupMemberships.Where(m => m.GroupId == id && valid.Contains(m.UserId)).Select(m => m.UserId).ToListAsync(ct);
        var added = valid.Except(existing).ToList();
        foreach (var userId in added) db.GroupMemberships.Add(new GroupMembership { GroupId = id, UserId = userId, ExpiresAt = input.ExpiresAt });
        audit.Enqueue(new AuditEntryAuditing("admin.group.members_added") { TargetType = "group", TargetId = id.ToString(), Data = new { users = added, input.ExpiresAt } });
        await db.SaveChangesAsync(ct);
        return new AddedCountResponseContracts(added.Count);
    }
}
