using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Services;

namespace Nexid.Authz.Rbac.Application.Features.Check;

public sealed class CheckQueryHandlerCheck(RbacEngineServices engine) : IQueryHandlerCqrs<CheckQueryCheck, EngineDecisionContracts>
{
    public Task<EngineDecisionContracts> HandleAsync(CheckQueryCheck query, CancellationToken ct) => engine.EvaluateAsync(EngineRequestsContracts.Validate(query.Request), ct);
}
