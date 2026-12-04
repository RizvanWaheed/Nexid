using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Groups.Application.Services;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Groups.Application.Features.Check;

public sealed class CheckQueryHandlerCheck(GroupsEngineServices engine) : IQueryHandlerCqrs<CheckQueryCheck, EngineDecisionContracts>
{
    public Task<EngineDecisionContracts> HandleAsync(CheckQueryCheck query, CancellationToken ct) => engine.EvaluateAsync(EngineRequestsContracts.Validate(query.Request), ct);
}

public sealed class BatchCheckQueryHandlerCheck(GroupsEngineServices engine) : IQueryHandlerCqrs<BatchCheckQueryCheck, EngineBatchResponseContracts>
{
    public async Task<EngineBatchResponseContracts> HandleAsync(BatchCheckQueryCheck query, CancellationToken ct)
    {
        if (query.Request.Items.Count > EngineRequestsContracts.MaxBatch) throw new DomainValidationExceptionDomain($"At most {EngineRequestsContracts.MaxBatch} items per batch.");
        var decisions = new List<EngineDecisionContracts>(query.Request.Items.Count);
        foreach (var item in query.Request.Items) decisions.Add(await engine.EvaluateAsync(EngineRequestsContracts.Validate(item), ct));
        return new EngineBatchResponseContracts(decisions);
    }
}

public sealed class GroupsOfQueryHandlerCheck(GroupsEngineServices engine) : IQueryHandlerCqrs<GroupsOfQueryCheck, NamesResponseContracts>
{
    public async Task<NamesResponseContracts> HandleAsync(GroupsOfQueryCheck query, CancellationToken ct)
    {
        var subject = Features.GroupsValidationFeatures.Member(query.Request.Subject);
        var (groups, _, revision) = await engine.ResolveAsync(subject, query.Request.Attributes, null, null, ct);
        return new NamesResponseContracts(groups.Select(g => g.Group).ToList(), revision);
    }
}
