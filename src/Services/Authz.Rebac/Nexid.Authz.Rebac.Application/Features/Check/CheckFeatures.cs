using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Rebac.Application.Services;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rebac.Application.Features.Check;

/// <summary>POST <c>/internal/v1/check</c> (and <c>/v1/rebac/evaluate</c>): The AuthZEN-shaped engine check.</summary>
public sealed record CheckQueryCheck(EngineCheckRequestContracts Request) : IQueryCqrs<EngineDecisionContracts>;

/// <summary>POST <c>/internal/v1/check/batch</c>.</summary>
public sealed record BatchCheckQueryCheck(EngineBatchRequestContracts Request) : IQueryCqrs<EngineBatchResponseContracts>;

public sealed class CheckQueryHandlerCheck(RebacEngineServices engine) : IQueryHandlerCqrs<CheckQueryCheck, EngineDecisionContracts>
{
    public Task<EngineDecisionContracts> HandleAsync(CheckQueryCheck query, CancellationToken ct) => engine.EvaluateAsync(EngineRequestsContracts.Validate(query.Request), ct);
}

public sealed class BatchCheckQueryHandlerCheck(RebacEngineServices engine) : IQueryHandlerCqrs<BatchCheckQueryCheck, EngineBatchResponseContracts>
{
    public async Task<EngineBatchResponseContracts> HandleAsync(BatchCheckQueryCheck query, CancellationToken ct)
    {
        if (query.Request.Items.Count > EngineRequestsContracts.MaxBatch) throw new DomainValidationExceptionDomain($"At most {EngineRequestsContracts.MaxBatch} items per batch.");
        var decisions = new List<EngineDecisionContracts>(query.Request.Items.Count);
        foreach (var item in query.Request.Items) decisions.Add(await engine.EvaluateAsync(EngineRequestsContracts.Validate(item), ct));
        return new EngineBatchResponseContracts(decisions);
    }
}
