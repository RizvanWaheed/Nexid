using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;
using static Nexid.Directory.Application.Features.Admin.AdminGroupSupportAdmin;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>Handles <see cref="CreateCommandGroups"/> (POST <c>/api/admin/groups</c>: Create group).</summary>
public sealed class CreateCommandHandlerGroups(IDirectoryDbContextAbstractions db, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<CreateCommandGroups, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandGroups command, CancellationToken ct)
    {
        var input = command.Input;
        Validate(input);
        if (await db.Groups.AnyAsync(x => x.Name == input.Name.Trim(), ct)) throw new ConflictExceptionDomain("A group with that name exists.");
        var group = new Group { Name = input.Name.Trim(), Description = input.Description, Requestable = input.Requestable, OwnerUserId = input.OwnerUserId };
        db.Groups.Add(group);
        audit.Enqueue(new AuditEntryAuditing("admin.group.created") { TargetType = "group", TargetId = group.Id.ToString(), Data = new { group.Name } });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.Created($"/api/admin/groups/{group.Id}", new { group.Id });
    }
}
