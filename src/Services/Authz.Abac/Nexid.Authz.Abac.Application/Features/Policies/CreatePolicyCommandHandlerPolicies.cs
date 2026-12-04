using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Abac.Application.Abstractions;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Abac.Application.Features.Policies;

public sealed class CreatePolicyCommandHandlerPolicies(IAbacDbContextAbstractions db, IRevisionWriterPersistence writer, TimeProvider time) : ICommandHandlerCqrs<CreatePolicyCommandPolicies, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreatePolicyCommandPolicies command, CancellationToken ct)
    {
        var policy = PolicyMappingFeatures.ToPolicy(command.Input);
        var (revision, _) = await writer.WriteAsync("policy.created", async _ =>
        {
            if (await db.Policies.AnyAsync(p => p.Name == policy.Name, ct)) throw new ConflictExceptionDomain($"Policy '{policy.Name}' exists.");
            policy.CreatedAt = policy.UpdatedAt = time.GetUtcNow();
            db.Policies.Add(policy);
            return (true, $"Created policy {policy.Name} ({policy.Rules.Count} rules, {(policy.Enabled ? "enabled" : "disabled")})");
        }, ct);
        return OutcomeCqrs.Created($"/v1/abac/policies/{policy.Name}", new WriteResultContracts(revision));
    }
}
