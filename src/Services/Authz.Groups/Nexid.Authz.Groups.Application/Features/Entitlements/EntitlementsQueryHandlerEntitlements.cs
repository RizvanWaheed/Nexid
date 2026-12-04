using Nexid.Authz;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Groups.Application.Services;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Groups.Application.Features.Entitlements;

/// <summary>Deny grants are reported separately: a permission in both lists is denied (deny overrides).</summary>
public sealed class EntitlementsQueryHandlerEntitlements(GroupsEngineServices engine, TimeProvider time) : IQueryHandlerCqrs<EntitlementsQueryEntitlements, EngineEntitlementsContracts>
{
    public async Task<EngineEntitlementsContracts> HandleAsync(EntitlementsQueryEntitlements query, CancellationToken ct)
    {
        if (!SubjectKey.TryParse(query.Request.Subject, out var subject)) throw new DomainValidationExceptionDomain("subject must be type:id.");
        var (groups, graph, revision) = await engine.ResolveAsync(subject, query.Request.Properties, null, null, ct);
        var now = time.GetUtcNow();
        var permit = new SortedSet<string>(StringComparer.Ordinal);
        var deny = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var g in groups)
            foreach (var grant in graph.GrantsOf(g.Group).Where(x => x.IsActive(now)))
                (grant.Effect == Effect.Deny ? deny : permit).Add(EntitlementFormatContracts.Scoped(grant.Permission, grant.Scope));
        return new EngineEntitlementsContracts(ServiceNames.Groups, revision,
            Groups: groups.Select(g => g.Group).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
            Permissions: [.. permit], DeniedPermissions: [.. deny]);
    }
}
