using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Security;
using Nexid.Authz.Groups.Application.Abstractions;
using Nexid.Authz.Groups.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Groups.Application.Features.Members;

public sealed class AddMemberCommandHandlerMembers(IGroupsDbContextAbstractions db, IRevisionWriterPersistence writer, ICallerSecurity caller, TimeProvider time)
    : ICommandHandlerCqrs<AddMemberCommandMembers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(AddMemberCommandMembers command, CancellationToken ct)
    {
        var member = GroupsValidationFeatures.Member(command.Input.Member);
        var now = time.GetUtcNow();
        if (command.Input.ExpiresAt is { } e && e <= now) throw GroupsValidationFeatures.Invalid("expiresAt", "Must be in the future.");
        var (revision, _) = await writer.WriteAsync("member.added", async _ =>
        {
            var groups = await db.Groups.AsNoTracking().ToListAsync(ct);
            var group = groups.SingleOrDefault(g => g.Name == command.Group) ?? throw new NotFoundExceptionDomain($"group:{command.Group}");
            GroupsValidationFeatures.Writable(group);
            if (group.Kind == GroupKind.Dynamic) throw new ConflictExceptionDomain("Dynamic groups have no explicit members; change the rule.", "dynamic_group");
            if (member.Type == SubjectKey.Group)
            {
                if (groups.All(g => g.Name != member.Id)) throw new NotFoundExceptionDomain(member.ToString());
                var edges = await db.Memberships.AsNoTracking().Where(m => m.Member.StartsWith("group:")).ToListAsync(ct);
                new GroupGraph(groups, edges, [], 0).EnsureNoCycle(group.Name, member.Id);
            }
            var key = member.ToString();
            if (await db.Memberships.AnyAsync(m => m.Group == group.Name && m.Member == key, ct))
                throw new ConflictExceptionDomain($"{key} is already a member of group:{group.Name}.", "already_member");
            db.Memberships.Add(new Membership { Group = group.Name, Member = key, ExpiresAt = command.Input.ExpiresAt, AddedBy = caller.Id, AddedAt = now });
            return (true, $"Added {key} to group {group.Name}");
        }, ct);
        return OutcomeCqrs.Ok(new WriteResultContracts(revision));
    }
}
