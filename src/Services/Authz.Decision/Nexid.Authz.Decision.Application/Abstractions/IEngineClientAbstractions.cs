using Nexid.Authz.Contracts;

namespace Nexid.Authz.Decision.Application.Abstractions;

/// <summary>Calls one policy engine's internal check API (internal token, tenant header, timeouts, retries).</summary>
public interface IEngineClientAbstractions
{
    Task<EngineDecisionContracts> CheckAsync(string engine, EngineCheckRequestContracts request, CancellationToken ct);

    /// <summary>The engine's share of a subject's entitlements (<c>/internal/v1/entitlements</c>).</summary>
    Task<EngineEntitlementsContracts> EntitlementsAsync(string engine, EntitlementsRequestContracts request, CancellationToken ct);
}

/// <summary>Asynchronous, bounded sink of the decision log (never blocks or fails a decision).</summary>
public interface IDecisionLogAbstractions
{
    void Enqueue(Domain.DecisionRecord record);
}
