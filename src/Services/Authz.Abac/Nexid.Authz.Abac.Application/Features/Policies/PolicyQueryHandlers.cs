using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Authz.Abac.Application.Abstractions;
using Nexid.Authz.Abac.Application.Contracts;
using Nexid.Authz.Abac.Application.Services;
using Nexid.Authz.Abac.Domain;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Authz.Abac.Application.Features.Policies;

public sealed class GetPolicyQueryHandlerPolicies([FromKeyedServices(DataSourcesCqrs.Read)] IAbacDbContextAbstractions db) : IQueryHandlerCqrs<GetPolicyQueryPolicies, PolicyViewContracts?>
{
    public async Task<PolicyViewContracts?> HandleAsync(GetPolicyQueryPolicies query, CancellationToken ct) =>
        await db.Policies.AsNoTracking().SingleOrDefaultAsync(p => p.Name == query.Name, ct) is { } p ? PolicyMappingFeatures.View(p) : null;
}

public sealed class ListPoliciesQueryHandlerPolicies([FromKeyedServices(DataSourcesCqrs.Read)] IAbacDbContextAbstractions db) : IQueryHandlerCqrs<ListPoliciesQueryPolicies, IReadOnlyList<PolicyViewContracts>>
{
    public async Task<IReadOnlyList<PolicyViewContracts>> HandleAsync(ListPoliciesQueryPolicies query, CancellationToken ct)
    {
        var policies = await db.Policies.AsNoTracking().OrderBy(p => p.Priority).ThenBy(p => p.Name).ToListAsync(ct);
        return policies
            .Where(p => query.ResourceType is null || p.ResourceTypes.Count == 0 || p.ResourceTypes.Contains(query.ResourceType))
            .Where(p => query.Action is null || p.Actions.Count == 0 || p.Actions.Contains(query.Action))
            .Select(PolicyMappingFeatures.View).ToList();
    }
}

public sealed class ValidatePolicyQueryHandlerPolicies(TimeProvider time) : IQueryHandlerCqrs<ValidatePolicyQueryPolicies, PolicyViewContracts>
{
    public Task<PolicyViewContracts> HandleAsync(ValidatePolicyQueryPolicies query, CancellationToken ct)
    {
        var policy = PolicyMappingFeatures.ToPolicy(query.Input);
        policy.CreatedAt = policy.UpdatedAt = time.GetUtcNow();
        return Task.FromResult(PolicyMappingFeatures.View(policy));
    }
}

/// <summary>Always explains; the response also shows the attribute variables the policies saw.</summary>
public sealed class TestPolicyQueryHandlerPolicies(AbacEngineServices engine) : IQueryHandlerCqrs<TestPolicyQueryPolicies, TestPolicyResponseContracts>
{
    public async Task<TestPolicyResponseContracts> HandleAsync(TestPolicyQueryPolicies query, CancellationToken ct)
    {
        var request = EngineRequestsContracts.Validate(query.Request.Request) with { Explain = true, Consistency = new ConsistencyContracts(ConsistencyContracts.FullyConsistent) };
        Func<IReadOnlyList<CompiledPolicy>, IReadOnlyList<CompiledPolicy>>? adjust = null;
        if (query.Request.Policy is { } input)
        {
            var draft = new CompiledPolicy(PolicyMappingFeatures.ToPolicy(input));
            adjust = saved => saved.Where(p => p.Policy.Name != draft.Policy.Name).Append(draft)
                .Where(p => p.Policy.Enabled).OrderBy(p => p.Policy.Priority).ThenBy(p => p.Policy.Name, StringComparer.Ordinal).ToList();
        }
        var (decision, result, variables) = await engine.EvaluateAsync(request, adjust, ct);
        return new TestPolicyResponseContracts(decision, result.Policies, variables);
    }
}
