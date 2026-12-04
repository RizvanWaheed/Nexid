using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Services;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rbac.Application.Features.Check;

public sealed class BatchCheckQueryHandlerCheck(RbacEngineServices engine) : IQueryHandlerCqrs<BatchCheckQueryCheck, EngineBatchResponseContracts>
{
    public async Task<EngineBatchResponseContracts> HandleAsync(BatchCheckQueryCheck query, CancellationToken ct)
    {
        if (query.Request.Items.Count > EngineRequestsContracts.MaxBatch) throw new DomainValidationExceptionDomain($"At most {EngineRequestsContracts.MaxBatch} items per batch.");
        var decisions = new List<EngineDecisionContracts>(query.Request.Items.Count);
        foreach (var item in query.Request.Items) decisions.Add(await engine.EvaluateAsync(EngineRequestsContracts.Validate(item), ct));
        return new EngineBatchResponseContracts(decisions);
    }
}
