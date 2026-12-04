using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Rbac.Application.Abstractions;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rbac.Application.Features.Assignments;

public sealed class RevokeAssignmentCommandHandlerAssignments(IRbacDbContextAbstractions db, IRevisionWriterPersistence writer) : ICommandHandlerCqrs<RevokeAssignmentCommandAssignments, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RevokeAssignmentCommandAssignments command, CancellationToken ct)
    {
        var (revision, _) = await writer.WriteAsync("assignment.revoked", async _ =>
        {
            var a = await db.Assignments.SingleOrDefaultAsync(x => x.Id == command.Id, ct) ?? throw new NotFoundExceptionDomain("Assignment");
            db.Assignments.Remove(a);
            return (true, $"Revoked {a.Role} from {a.Subject} at {a.Scope}");
        }, ct);
        return OutcomeCqrs.Ok(new WriteResultContracts(revision));
    }
}
