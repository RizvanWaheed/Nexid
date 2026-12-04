using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;
using static Nexid.Directory.Application.Features.Admin.AdminGroupSupportAdmin;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>Handles <see cref="UpdateCommandGroups"/> (PUT <c>/api/admin/groups/{id:guid}</c>: Update group).</summary>
public sealed class UpdateCommandHandlerGroups(IDirectoryDbContextAbstractions db, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<UpdateCommandGroups, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateCommandGroups command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        Validate(input);
        var group = await db.Groups.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundExceptionDomain("Group");
        if (group.Source == IdentitySourceDomain.Local) group.Name = input.Name.Trim();
        group.Description = input.Description;
        group.Requestable = input.Requestable;
        group.OwnerUserId = input.OwnerUserId;
        audit.Enqueue(new AuditEntryAuditing("admin.group.updated") { TargetType = "group", TargetId = id.ToString() });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.NoContent();
    }
}
