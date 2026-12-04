using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Abac.Application.Abstractions;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Abac.Application.Features.Policies;

public sealed class DeletePolicyCommandHandlerPolicies(IAbacDbContextAbstractions db, IRevisionWriterPersistence writer) : ICommandHandlerCqrs<DeletePolicyCommandPolicies, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeletePolicyCommandPolicies command, CancellationToken ct)
    {
        var (revision, _) = await writer.WriteAsync("policy.deleted", async _ =>
        {
            var policy = await db.Policies.SingleOrDefaultAsync(p => p.Name == command.Name, ct) ?? throw new NotFoundExceptionDomain($"Policy '{command.Name}'");
            db.Policies.Remove(policy);
            return (true, $"Deleted policy {policy.Name} (version {policy.Version})");
        }, ct);
        return OutcomeCqrs.Ok(new WriteResultContracts(revision));
    }
}
