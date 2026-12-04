using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Abac.Application.Abstractions;
using Nexid.Authz;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Abac.Application.Features.Entitlements;

/// <summary>POST <c>/internal/v1/entitlements</c>: The requested stored attributes of a subject (none when no names are requested).</summary>
public sealed record EntitlementsQueryEntitlements(EntitlementsRequestContracts Request) : IQueryCqrs<EngineEntitlementsContracts>;

/// <summary>
/// Only top-level attributes named in the request are returned, so the tenant decides what may leave the service
/// (e.g. <c>department</c>, <c>clearance</c>, never everything stored).
/// </summary>
public sealed class EntitlementsQueryHandlerEntitlements(IAbacDbContextAbstractions db, SnapshotCachePersistence cache) : IQueryHandlerCqrs<EntitlementsQueryEntitlements, EngineEntitlementsContracts>
{
    public async Task<EngineEntitlementsContracts> HandleAsync(EntitlementsQueryEntitlements query, CancellationToken ct)
    {
        if (!SubjectKey.TryParse(query.Request.Subject, out var subject)) throw new DomainValidationExceptionDomain("subject must be type:id.");
        var revision = await cache.RevisionAsync(null, ct);
        var names = (query.Request.Attributes ?? []).ToHashSet(StringComparer.Ordinal);
        if (names.Count == 0) return new EngineEntitlementsContracts(ServiceNames.Abac, revision, Attributes: []);

        var key = subject.ToString();
        var json = await db.AttributeRecords.AsNoTracking().Where(r => r.Key == key).Select(r => r.AttributesJson).FirstOrDefaultAsync(ct);
        var attributes = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        if (json is not null)
        {
            using var doc = JsonDocument.Parse(json);
            foreach (var p in doc.RootElement.EnumerateObject().Where(p => names.Contains(p.Name)))
                attributes[p.Name] = p.Value.Clone();
        }
        return new EngineEntitlementsContracts(ServiceNames.Abac, revision, Attributes: attributes);
    }
}
