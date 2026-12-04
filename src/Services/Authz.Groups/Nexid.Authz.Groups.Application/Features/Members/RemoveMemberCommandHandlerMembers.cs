using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Groups.Application.Abstractions;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Groups.Application.Features.Members;

public sealed class RemoveMemberCommandHandlerMembers(IGroupsDbContextAbstractions db, IRevisionWriterPersistence writer) : ICommandHandlerCqrs<RemoveMemberCommandMembers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RemoveMemberCommandMembers command, CancellationToken ct)
    {
        var member = GroupsValidationFeatures.Member(command.Member).ToString();
        var (revision, _) = await writer.WriteAsync("member.removed", async _ =>
        {
            var group = await db.Groups.AsNoTracking().SingleOrDefaultAsync(g => g.Name == command.Group, ct) ?? throw new NotFoundExceptionDomain($"group:{command.Group}");
            GroupsValidationFeatures.Writable(group);
            var m = await db.Memberships.SingleOrDefaultAsync(x => x.Group == group.Name && x.Member == member, ct)
                    ?? throw new NotFoundExceptionDomain($"Membership of {member} in group:{group.Name}");
            db.Memberships.Remove(m);
            return (true, $"Removed {member} from group {group.Name}");
        }, ct);
        return OutcomeCqrs.Ok(new WriteResultContracts(revision));
    }
}
