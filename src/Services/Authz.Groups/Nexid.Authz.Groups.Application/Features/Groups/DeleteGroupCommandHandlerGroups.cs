using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Groups.Application.Abstractions;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Groups.Application.Features.Groups;

public sealed class DeleteGroupCommandHandlerGroups(IGroupsDbContextAbstractions db, IRevisionWriterPersistence writer) : ICommandHandlerCqrs<DeleteGroupCommandGroups, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteGroupCommandGroups command, CancellationToken ct)
    {
        var (revision, _) = await writer.WriteAsync("group.deleted", async _ =>
        {
            var group = await db.Groups.SingleOrDefaultAsync(g => g.Name == command.Name, ct) ?? throw new NotFoundExceptionDomain($"group:{command.Name}");
            var asMember = "group:" + group.Name;
            var members = await db.Memberships.Where(m => m.Group == group.Name || m.Member == asMember).ExecuteDeleteAsync(ct);
            var grants = await db.Grants.Where(g => g.Group == group.Name).ExecuteDeleteAsync(ct);
            db.Groups.Remove(group);
            return (true, $"Deleted group {group.Name} ({members} memberships, {grants} grants)");
        }, ct);
        return OutcomeCqrs.Ok(new WriteResultContracts(revision));
    }
}
