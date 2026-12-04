using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Rbac.Application.Abstractions;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rbac.Application.Features.Sod;

public sealed class DeleteSodCommandHandlerSod(IRbacDbContextAbstractions db, IRevisionWriterPersistence writer) : ICommandHandlerCqrs<DeleteSodCommandSod, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteSodCommandSod command, CancellationToken ct)
    {
        var (revision, _) = await writer.WriteAsync("sod.deleted", async _ =>
        {
            var c = await db.SodConstraints.SingleOrDefaultAsync(x => x.Id == command.Id, ct) ?? throw new NotFoundExceptionDomain("Constraint");
            db.SodConstraints.Remove(c);
            return (true, $"Deleted SoD {c.Name}");
        }, ct);
        return OutcomeCqrs.Ok(new WriteResultContracts(revision));
    }
}
