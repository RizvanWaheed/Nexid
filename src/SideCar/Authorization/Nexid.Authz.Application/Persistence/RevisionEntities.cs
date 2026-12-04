using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Persistence;

/// <summary>
/// Per-tenant, per-service monotonic revision. Every write increments it in the write's transaction (the row update
/// also serialises concurrent writers of a tenant), so it doubles as a consistency token (<c>at_least_as_fresh</c>)
/// and as the cache key of compiled snapshots.
/// </summary>
public sealed class TenantRevisionPersistence : ITenantOwnedDomain
{
    public Guid TenantId { get; set; }
    public long Value { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>Append-only history of configuration changes (who changed what, at which revision).</summary>
public sealed class ChangeRecordPersistence : ITenantOwnedDomain
{
    public long Id { get; set; }
    public Guid TenantId { get; set; }
    public long Revision { get; set; }
    public DateTimeOffset At { get; set; }
    /// <summary><c>user:…</c>, <c>client:…</c> or <c>service:…</c>.</summary>
    public required string Actor { get; set; }
    /// <summary>Dotted event name, e.g. <c>role.created</c>, <c>assignment.revoked</c>, <c>tuples.written</c>.</summary>
    public required string Kind { get; set; }
    public required string Summary { get; set; }
}
