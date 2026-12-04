using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Services;
using Nexid.Authz.Decision.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Decision.Application.Features.Entitlements;

/// <summary>
/// GET <c>/v1/decision/entitlements/{subject}</c> (and <c>/me</c>): A subject's roles, groups, permissions and
/// attributes per the tenant's profile, from the cache when fresh (<c>?consistency=fully_consistent</c> recomputes).
/// </summary>
public sealed record GetEntitlementsQueryEntitlements(string Subject, string? Consistency) : IQueryCqrs<EntitlementsViewContracts>;

/// <summary>POST <c>/internal/v1/token-entitlements</c>: The claims Nexid adds to a token it is issuing.</summary>
public sealed record TokenEntitlementsQueryEntitlements(TokenEntitlementsRequestContracts Request) : IQueryCqrs<TokenEntitlementsResponseContracts>;

public sealed class GetEntitlementsQueryHandlerEntitlements(EntitlementService service) : IQueryHandlerCqrs<GetEntitlementsQueryEntitlements, EntitlementsViewContracts>
{
    public async Task<EntitlementsViewContracts> HandleAsync(GetEntitlementsQueryEntitlements query, CancellationToken ct)
    {
        if (!SubjectKey.TryParse(query.Subject, out var subject) || subject.Id == "*") throw new DomainValidationExceptionDomain("subject must be type:id.");
        var consistency = query.Consistency switch
        {
            null or "" or ConsistencyContracts.MinimizeLatency => null,
            ConsistencyContracts.FullyConsistent => new ConsistencyContracts(ConsistencyContracts.FullyConsistent),
            _ => throw new DomainValidationExceptionDomain("consistency must be minimize_latency or fully_consistent."),
        };
        try
        {
            var (entitlements, profile, cached) = await service.GetAsync(subject.ToString(), consistency, ct);
            return EntitlementsViewContracts.From(entitlements, profile.Delivery, cached);
        }
        catch (EntitlementsUnavailableExceptionServices ex)
        {
            throw new ServiceUnavailableException(ex.Message);
        }
    }
}

/// <summary>
/// Never fails token issuance: if an engine is down the answer is <c>apply:false</c> with an error, Nexid issues the
/// token without entitlements and marks it <c>authz_mode=api</c>, so applications fall back to asking (fail closed:
/// a missing claim grants nothing).
/// </summary>
public sealed class TokenEntitlementsQueryHandlerEntitlements(EntitlementService service) : IQueryHandlerCqrs<TokenEntitlementsQueryEntitlements, TokenEntitlementsResponseContracts>
{
    private static readonly Dictionary<string, System.Text.Json.JsonElement> ApiOnly = new()
    {
        [EntitlementClaims.Mode] = System.Text.Json.JsonSerializer.SerializeToElement(EntitlementClaims.ModeApi),
    };

    public async Task<TokenEntitlementsResponseContracts> HandleAsync(TokenEntitlementsQueryEntitlements query, CancellationToken ct)
    {
        var r = query.Request;
        if (!SubjectKey.TryParse(r.Subject, out var subject) || subject.Id == "*") throw new DomainValidationExceptionDomain("subject must be type:id.");
        try
        {
            var set = await service.ForTokenAsync(subject.ToString(), r.Scopes ?? [], r.Properties, ct);
            return set is null
                ? new TokenEntitlementsResponseContracts(false, EntitlementClaims.ModeApi, new Dictionary<string, System.Text.Json.JsonElement>(), false)
                : new TokenEntitlementsResponseContracts(true, set.Mode, set.Claims, set.IdToken, set.Overage);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && ex is not DomainValidationExceptionDomain)
        {
            return new TokenEntitlementsResponseContracts(true, EntitlementClaims.ModeApi, ApiOnly, false, Error: ex.Message);
        }
    }
}
