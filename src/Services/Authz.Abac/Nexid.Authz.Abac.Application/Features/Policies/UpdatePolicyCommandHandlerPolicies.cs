using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Abac.Application.Abstractions;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Abac.Application.Features.Policies;

public sealed class UpdatePolicyCommandHandlerPolicies(IAbacDbContextAbstractions db, IRevisionWriterPersistence writer, TimeProvider time) : ICommandHandlerCqrs<UpdatePolicyCommandPolicies, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdatePolicyCommandPolicies command, CancellationToken ct)
    {
        var input = command.Input with { Name = command.Name };
        PolicyMappingFeatures.ToPolicy(input); // validate before opening the transaction
        var (revision, version) = await writer.WriteAsync("policy.updated", async _ =>
        {
            var policy = await db.Policies.SingleOrDefaultAsync(p => p.Name == command.Name, ct) ?? throw new NotFoundExceptionDomain($"Policy '{command.Name}'");
            PolicyMappingFeatures.ToPolicy(input, policy);
            policy.Version++;
            policy.UpdatedAt = time.GetUtcNow();
            return (policy.Version, $"Updated policy {policy.Name} to version {policy.Version} ({(policy.Enabled ? "enabled" : "disabled")})");
        }, ct);
        return OutcomeCqrs.Ok(new { revision, version });
    }
}
