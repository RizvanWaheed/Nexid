using Nexid.Authz.Abac.Application.Services;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Abac.Application.Features.Check;

/// <summary>POST <c>/v1/abac/check</c> and <c>/internal/v1/check</c>: Evaluate one request with ABAC policies only.</summary>
public sealed record CheckQueryCheck(EngineCheckRequestContracts Request) : IQueryCqrs<EngineDecisionContracts>;

/// <summary>POST <c>/internal/v1/check/batch</c>.</summary>
public sealed record BatchCheckQueryCheck(EngineBatchRequestContracts Request) : IQueryCqrs<EngineBatchResponseContracts>;

public sealed class CheckQueryHandlerCheck(AbacEngineServices engine) : IQueryHandlerCqrs<CheckQueryCheck, EngineDecisionContracts>
{
    public async Task<EngineDecisionContracts> HandleAsync(CheckQueryCheck query, CancellationToken ct) =>
        (await engine.EvaluateAsync(EngineRequestsContracts.Validate(query.Request), null, ct)).Decision;
}

public sealed class BatchCheckQueryHandlerCheck(AbacEngineServices engine) : IQueryHandlerCqrs<BatchCheckQueryCheck, EngineBatchResponseContracts>
{
    public async Task<EngineBatchResponseContracts> HandleAsync(BatchCheckQueryCheck query, CancellationToken ct)
    {
        if (query.Request.Items.Count > EngineRequestsContracts.MaxBatch) throw new DomainValidationExceptionDomain($"At most {EngineRequestsContracts.MaxBatch} items per batch.");
        var decisions = new List<EngineDecisionContracts>(query.Request.Items.Count);
        foreach (var item in query.Request.Items) decisions.Add((await engine.EvaluateAsync(EngineRequestsContracts.Validate(item), null, ct)).Decision);
        return new EngineBatchResponseContracts(decisions);
    }
}
