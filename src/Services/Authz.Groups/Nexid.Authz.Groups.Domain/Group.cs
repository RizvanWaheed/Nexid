using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Groups.Domain;

public enum GroupKind
{
    /// <summary>Members are listed explicitly (users, clients, other groups).</summary>
    Static = 0,
    /// <summary>Members are every subject whose attributes satisfy <see cref="Group.Rule"/>, evaluated at check time.</summary>
    Dynamic = 1,
}

/// <summary>Where a group is managed; synced groups are owned by their source and are read-only through the API.</summary>
public enum GroupSource
{
    Local = 0,
    Nexid = 1,
    External = 2,
}

/// <summary>
/// A group of subjects. Groups nest (a group can be a member of another group), and membership is transitive:
/// a member of <c>emea-sales</c> that is a member of <c>sales</c> is also in <c>sales</c>.
/// </summary>
public sealed class Group : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }

    /// <summary>Unique slug used as <c>group:{name}</c>.</summary>
    public required string Name { get; set; }
    public string? DisplayName { get; set; }
    public string? Description { get; set; }
    public GroupKind Kind { get; set; }

    /// <summary>Dynamic groups: a NAEL condition over <c>subject</c> (attributes passed in the request or stored), e.g. <c>subject.department == 'sales' &amp;&amp; subject.country in ['DE','AT']</c>.</summary>
    public string? Rule { get; set; }

    public GroupSource Source { get; set; }
    /// <summary>Identifier in the source (the Nexid group id for synced groups).</summary>
    public string? ExternalId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>"<see cref="Member"/> is in <see cref="Group"/>"; <see cref="Member"/> may itself be <c>group:…</c> (nesting).</summary>
public sealed class Membership : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public required string Group { get; set; }
    public required string Member { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public required string AddedBy { get; set; }
    public DateTimeOffset AddedAt { get; set; }

    public bool IsActive(DateTimeOffset now) => ExpiresAt is null || ExpiresAt > now;
}

/// <summary>
/// Group-based access control: the group's members may (Permit) or may not (Deny) perform the matching actions on
/// resources at or below <see cref="Scope"/>. Deny grants override permit grants in this engine.
/// </summary>
public sealed class GroupGrant : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public required string Group { get; set; }
    /// <summary><c>resourceType:action</c> with <c>*</c> wildcards.</summary>
    public required string Permission { get; set; }
    public string Scope { get; set; } = "/";
    public Effect Effect { get; set; } = Effect.Permit;
    public DateTimeOffset? ExpiresAt { get; set; }
    public string? Reason { get; set; }
    public required string CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public bool IsActive(DateTimeOffset now) => ExpiresAt is null || ExpiresAt > now;
}
