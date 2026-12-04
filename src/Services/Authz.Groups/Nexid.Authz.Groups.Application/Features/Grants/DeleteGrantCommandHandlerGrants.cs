using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Groups.Application.Abstractions;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Groups.Application.Features.Grants;

public sealed class DeleteGrantCommandHandlerGrants(IGroupsDbContextAbstractions db, IRevisionWriterPersistence writer) : ICommandHandlerCqrs<DeleteGrantCommandGrants, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteGrantCommandGrants command, CancellationToken ct)
    {
        var (revision, _) = await writer.WriteAsync("grant.deleted", async _ =>
        {
            var g = await db.Grants.SingleOrDefaultAsync(x => x.Id == command.Id, ct) ?? throw new NotFoundExceptionDomain("Grant");
            db.Grants.Remove(g);
            return (true, $"Deleted grant {g.Effect} {g.Permission} at {g.Scope} of group {g.Group}");
        }, ct);
        return OutcomeCqrs.Ok(new WriteResultContracts(revision));
    }
}
